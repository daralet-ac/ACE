using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Arena;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Network.GameEvent.Events;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.Network.Structure;

namespace ACE.Server.WorldObjects;

/// <summary>
/// A Gearcrafting gadget (PropertyInt.GadgetKind). daralet-design/crafting/gearcrafting.md, "Gadgets".
/// </summary>
public enum GadgetKind
{
    None = 0,
    HornOfLeadership = 1,
    MedalOfVigor = 2,
    MedalOfIntellect = 3,
    Lens = 4,
    MaskOfGuile = 5,
}

/// <summary>
/// Using a gadget from the pack: it casts its spell (SpellDID) on the fellowship or the user, and spends GadgetManaCost of
/// its mana (ItemCurMana; a mana stone refills it). The Horn adds the user's Leadership, the Medals each fellow's Loyalty.
/// The shared cooldown (SharedCooldown, CooldownDuration) and the level requirement (UseRequiresLevel) are the usual
/// use checks in WorldObject_Use, and Gem.CheckUseRequirements refuses a gadget without the mana for a use; all before this.
/// </summary>
public static class Gadgets
{
    public static bool IsFellowshipGadget(GadgetKind kind)
    {
        return kind is GadgetKind.HornOfLeadership or GadgetKind.MedalOfVigor or GadgetKind.MedalOfIntellect;
    }

    /// <summary>
    /// Who a gadget's spell lands on: for a fellowship gadget, the user and every living fellow, wherever they are (only
    /// the user when not in a fellowship); otherwise only the user. The arena keeps its fighters' buffs to their own side.
    /// </summary>
    public static List<Player> GetTargets(Player player, GadgetKind kind)
    {
        var targets = new List<Player> { player };

        if (!IsFellowshipGadget(kind) || player.Fellowship == null)
        {
            return targets;
        }

        foreach (var fellow in player.Fellowship.GetFellowshipMembers().Values)
        {
            if (fellow == player || fellow.IsDead)
            {
                continue;
            }

            if (ArenaManager.CheckPlayerVsPlayer(player, fellow, harmful: false) == ArenaVerdict.Refused)
            {
                continue;
            }

            targets.Add(fellow);
        }

        return targets;
    }

    /// <summary>
    /// True for the Horn's and Medals' spells
    /// </summary>
    public static bool IsFellowshipBuff(uint spellId)
    {
        return FirstSpell.Any(gadget => IsFellowshipGadget(gadget.Key) && spellId >= gadget.Value && spellId <= gadget.Value + 6);
    }

    /// <summary>
    /// The Horn and Medal buffs last only while the player is in the fellowship: takes off the ones that came from someone
    /// else's gadget. Buffs from the player's own gadgets stay, since those work without a fellowship.
    /// </summary>
    public static void RemoveFellowshipBuffs(Player player)
    {
        var buffs = player
            .Biota.PropertiesEnchantmentRegistry.Clone(player.BiotaDatabaseLock)
            ?.Where(entry =>
                entry.SpellId > 0
                && IsFellowshipBuff((uint)entry.SpellId)
                && player.GetInventoryItem(entry.CasterObjectId) == null
            )
            .ToList();

        if (buffs == null || buffs.Count == 0)
        {
            return;
        }

        player.EnchantmentManager.Dispel(buffs);
        player.Session?.Network.EnqueueSend(
            new GameMessageSystemChat("You lose your fellows' Horn and Medal buffs as you leave the fellowship.", ChatMessageType.Magic)
        );
    }

    /// <summary>
    /// The Horn and Medal buff of each kind a new fellow gets: the strongest, then the one with the most time left. None of
    /// a kind they already have as strong for as long.
    /// </summary>
    internal static List<PropertiesEnchantmentRegistry> GetBuffsToShare(
        IEnumerable<PropertiesEnchantmentRegistry> fellowsBuffs,
        IReadOnlyCollection<PropertiesEnchantmentRegistry> ownBuffs
    )
    {
        return fellowsBuffs
            .Where(entry => entry.SpellId > 0 && IsFellowshipBuff((uint)entry.SpellId) && SecondsLeft(entry) > 0)
            .GroupBy(entry => entry.SpellCategory)
            .Select(kind => kind.OrderByDescending(entry => entry.PowerLevel).ThenByDescending(SecondsLeft).First())
            .Where(entry =>
                !ownBuffs.Any(own =>
                    own.SpellCategory == entry.SpellCategory
                    && own.PowerLevel >= entry.PowerLevel
                    && SecondsLeft(own) >= SecondsLeft(entry)
                )
            )
            .ToList();
    }

    /// <summary>
    /// StartTime counts down from 0 as an enchantment runs
    /// </summary>
    private static double SecondsLeft(PropertiesEnchantmentRegistry entry)
    {
        return entry.Duration + entry.StartTime;
    }

    /// <summary>
    /// Someone who joins a fellowship gets the Horn and Medal buffs its members have, for the time those have left. The
    /// Horn's bonus is still its user's Leadership, and a Medal's is the new fellow's own Loyalty. Runs in their own tick.
    /// </summary>
    public static void ShareActiveBuffs(Player player, Fellowship fellowship)
    {
        if (player.Fellowship != fellowship || player.IsDead || player.IsLoggingOut || player.Session == null)
        {
            return;
        }

        var fellowsBuffs = fellowship
            .GetFellowshipMembers()
            .Values.Where(fellow =>
                fellow != player && ArenaManager.CheckPlayerVsPlayer(fellow, player, harmful: false) != ArenaVerdict.Refused
            )
            .SelectMany(fellow => fellow.Biota.PropertiesEnchantmentRegistry.Clone(fellow.BiotaDatabaseLock) ?? []);
        var ownBuffs = player.Biota.PropertiesEnchantmentRegistry.Clone(player.BiotaDatabaseLock) ?? [];

        foreach (var buff in GetBuffsToShare(fellowsBuffs, ownBuffs))
        {
            var spellId = (uint)buff.SpellId;
            var spell = new Spell(spellId);

            if (spell.NotFound || spell._spell == null)
            {
                continue;
            }

            var value = buff.StatModValue;

            foreach (var kind in new[] { GadgetKind.MedalOfVigor, GadgetKind.MedalOfIntellect })
            {
                var grade = GetGrade(kind, spellId);

                if (grade > 0)
                {
                    value = spell.BaseStatModVal + SkillBonus(kind, grade, (int)player.GetCreatureSkill(Skill.Loyalty).Current);
                }
            }

            // an older buff from the same gadget
            var older = player.EnchantmentManager.GetEnchantment(spellId, buff.CasterObjectId);

            if (older != null)
            {
                player.EnchantmentManager.Dispel(older);
            }

            var entry = player.EnchantmentManager.Add(spell, null, null).Enchantment;

            // from the same gadget, so leaving the fellowship takes it off (RemoveFellowshipBuffs)
            entry.CasterObjectId = buff.CasterObjectId;
            entry.StatModValue = value;
            entry.Duration = buff.Duration;
            entry.StartTime = buff.StartTime;

            player.Session.Network.EnqueueSend(
                new GameEventMagicUpdateEnchantment(player.Session, new Enchantment(player, entry)),
                new GameMessageSystemChat(
                    $"You share your fellowship's {spell.Name}, with {WeaponTreatment.FormatTime(SecondsLeft(entry))} left.",
                    ChatMessageType.Magic
                )
            );
            player.HandleSpellHooks(spell);
        }
    }

    /// <summary>
    /// Leadership (Horn) or Loyalty (Medals) counts toward the bonus up to this much skill
    /// </summary>
    public const int BonusSkillCap = 200;

    /// <summary>
    /// Each gadget's grade I spell; grades II-VII follow it in order (daralet-design/crafting/gearcrafting.md, IDs)
    /// </summary>
    private static readonly Dictionary<GadgetKind, uint> FirstSpell = new()
    {
        [GadgetKind.HornOfLeadership] = 6895,
        [GadgetKind.MedalOfVigor] = 6902,
        [GadgetKind.MedalOfIntellect] = 6909,
        [GadgetKind.Lens] = 6916,
        [GadgetKind.MaskOfGuile] = 6923,
    };

    /// <summary>
    /// A gadget's grade, 1 (Lead) to 7 (Platinum), from its spell; 0 when the spell isn't one of its seven
    /// </summary>
    public static int GetGrade(GadgetKind kind, uint spellId)
    {
        if (!FirstSpell.TryGetValue(kind, out var first) || spellId < first || spellId > first + 6)
        {
            return 0;
        }

        return (int)(spellId - first) + 1;
    }

    /// <summary>
    /// The skill that adds to a gadget's buff: the user's Leadership for the Horn, each fellow's own Loyalty for the
    /// Medals. Lens and Mask have none.
    /// </summary>
    public static Skill? BonusSkill(GadgetKind kind)
    {
        return kind switch
        {
            GadgetKind.HornOfLeadership => Skill.Leadership,
            GadgetKind.MedalOfVigor or GadgetKind.MedalOfIntellect => Skill.Loyalty,
            _ => null,
        };
    }

    /// <summary>
    /// What a gadget's buff gives per grade (the spells' own values)
    /// </summary>
    private static int BuffPerGrade(GadgetKind kind)
    {
        return kind switch
        {
            GadgetKind.HornOfLeadership => 4,
            GadgetKind.MedalOfVigor or GadgetKind.MedalOfIntellect => 6,
            _ => 0,
        };
    }

    /// <summary>
    /// The bonus to the buff: up to half of it at BonusSkillCap, and in proportion under that
    /// (Leadership 200 adds 14 to a Platinum Horn's 28, Loyalty 200 adds 21 to a Platinum Medal's 42)
    /// </summary>
    public static int SkillBonus(GadgetKind kind, int grade, int skill)
    {
        if (grade <= 0 || skill <= 0)
        {
            return 0;
        }

        return BuffPerGrade(kind) * grade * Math.Min(skill, BonusSkillCap) / (2 * BonusSkillCap);
    }

    public static bool HasManaForUse(int? curMana, int? manaCost)
    {
        var cost = manaCost ?? 0;

        return cost <= 0 || (curMana ?? 0) >= cost;
    }

    /// <summary>
    /// The mana left after one use: never below zero
    /// </summary>
    public static int ManaAfterUse(int? curMana, int? manaCost)
    {
        return Math.Max((curMana ?? 0) - (manaCost ?? 0), 0);
    }

    public static string OutOfManaMessage(string gadgetName)
    {
        return $"Your {gadgetName} is out of mana. Use a Mana Charge on it to refill it.";
    }

    public static void Use(Player player, Gem gadget)
    {
        var kind = (GadgetKind)(gadget.GadgetKind ?? 0);

        if (kind == GadgetKind.None || gadget.SpellDID == null)
        {
            return;
        }

        var spellId = gadget.SpellDID.Value;
        var spell = new Spell(spellId);

        if (spell.NotFound || spell._spell == null)
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat($"The {gadget.Name} doesn't seem to work.", ChatMessageType.Broadcast)
            );
            return;
        }

        var grade = GetGrade(kind, spellId);
        var bonusSkill = BonusSkill(kind);
        var targets = GetTargets(player, kind);

        // the Horn's bonus is the user's Leadership, the same for everyone it reaches
        var hornBonus =
            bonusSkill == Skill.Leadership ? SkillBonus(kind, grade, (int)player.GetCreatureSkill(Skill.Leadership).Current) : 0;

        // a fellow can be anywhere, so the spell lands on them in their own tick (or once they're out of portal space)
        void CastOn(Player target)
        {
            var bonus = hornBonus;

            if (bonusSkill == Skill.Loyalty)
            {
                bonus = SkillBonus(kind, grade, (int)target.GetCreatureSkill(Skill.Loyalty).Current);
            }

            var targetSpell = spell;

            if (bonus > 0 && spell.BaseStatModVal > 0)
            {
                targetSpell = new Spell(spellId);
                targetSpell.SpellStatModVal = (spell.BaseStatModVal + bonus) / spell.BaseStatModVal;
            }

            player.TryCastSpell_Inner(targetSpell, target, gadget, tryResist: false);

            if (bonus > 0)
            {
                var skillName = bonusSkill == Skill.Leadership ? "Leadership" : "Loyalty";
                var whose = bonusSkill == Skill.Leadership && target != player ? $"{player.Name}'s" : "Your";
                target.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"{whose} {skillName} adds {bonus} to {spell.Name}.",
                        ChatMessageType.Broadcast
                    )
                );
            }
        }

        var fellowship = player.Fellowship;

        foreach (var target in targets)
        {
            if (target == player)
            {
                CastOn(player);
                continue;
            }

            target.EnqueueAction(
                new ActionEventDelegate(() =>
                {
                    if (target.Fellowship == fellowship && !target.IsLoggingOut && !player.IsLoggingOut && player.Session != null)
                    {
                        CastOn(target);
                    }
                })
            );
        }

        if (IsFellowshipGadget(kind) && fellowship != null)
        {
            var others = targets.Count - 1;
            var reached = others == 1 ? "1 fellow" : $"{others} fellows";
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat($"Your {gadget.Name} reaches you and {reached}.", ChatMessageType.Broadcast)
            );
        }

        if (gadget.UseSound > 0)
        {
            player.Session.Network.EnqueueSend(new GameMessageSound(player.Guid, gadget.UseSound));
        }

        var mana = ManaAfterUse(gadget.ItemCurMana, gadget.GadgetManaCost);
        player.UpdateProperty(gadget, PropertyInt.ItemCurMana, mana);

        if (!HasManaForUse(mana, gadget.GadgetManaCost))
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(OutOfManaMessage(gadget.Name), ChatMessageType.Broadcast)
            );
        }
    }
}
