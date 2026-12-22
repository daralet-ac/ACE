using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Common;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Managers;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.WorldObjects;

/// <summary>
/// The armor treatments, set by PropertyInt.ArmorTreatmentKind on the treatment item.
/// </summary>
public enum ArmorTreatmentKind
{
    /// <summary>
    /// Armorsmithing, made from Chitin: slashing, piercing and bludgeoning
    /// </summary>
    TemperingCompound = 1,

    /// <summary>
    /// Leatherworking, made from leather: acid and cold
    /// </summary>
    HideDubbin = 2,

    /// <summary>
    /// Weaving, made from fur: fire and lightning
    /// </summary>
    FurLining = 3,

    /// <summary>
    /// Leatherworking unique craft: Deception for each treated worn piece
    /// </summary>
    StalkersDubbin = 4,

    /// <summary>
    /// Leatherworking unique craft: attunes to the first creature type that damages the wearer, then takes less damage from it
    /// </summary>
    HuntersWraps = 5,

    /// <summary>
    /// Weaving unique craft: a little more protection against every damage type
    /// </summary>
    GossamerLining = 6,

    /// <summary>
    /// Armorsmithing unique craft: reflects part of the melee damage the wearer takes
    /// </summary>
    SpikedPlating = 7,

    /// <summary>
    /// Armorsmithing unique craft: critical damage resistance rating for each treated worn piece
    /// </summary>
    QuenchedSteel = 8,

    /// <summary>
    /// Jewelcrafting unique craft, on jewelry: damage rating for each polished worn piece
    /// </summary>
    JewelersPolish = 9,
}

/// <summary>
/// Armor treatments. A piece of armor holds one at a time, for an hour. While it lasts, the piece's protection
/// against the treatment's damage types rises by a share of its own ArmorModVs value (server property
/// armor_treatment_bonus). Using another kind asks first, then replaces it; using the same kind starts its hour again.
/// Used on yourself, a treatment covers every worn piece it can, one item per piece.
/// </summary>
public class ArmorTreatment : Stackable
{
    /// <summary>
    /// A new biota be created taking all of its values from weenie.
    /// </summary>
    public ArmorTreatment(Weenie weenie, ObjectGuid guid)
        : base(weenie, guid)
    {
        SetEphemeralValues();
    }

    /// <summary>
    /// Restore a WorldObject from the database.
    /// </summary>
    public ArmorTreatment(Biota biota)
        : base(biota)
    {
        SetEphemeralValues();
    }

    private void SetEphemeralValues() { }

    /// <summary>
    /// How long a treatment lasts, in seconds
    /// </summary>
    public const double DurationSeconds = 3600;

    public static ArmorTreatmentKind? GetKind(WorldObject obj)
    {
        var kind = obj?.GetProperty(PropertyInt.ArmorTreatmentKind);

        return kind is >= (int)ArmorTreatmentKind.TemperingCompound and <= (int)ArmorTreatmentKind.JewelersPolish
            ? (ArmorTreatmentKind)kind.Value
            : null;
    }

    /// <summary>
    /// The damage types a treatment protects against
    /// </summary>
    public static DamageType GetDamageTypes(ArmorTreatmentKind kind)
    {
        return kind switch
        {
            ArmorTreatmentKind.TemperingCompound => DamageType.Slash | DamageType.Pierce | DamageType.Bludgeon,
            ArmorTreatmentKind.HideDubbin => DamageType.Acid | DamageType.Cold,
            ArmorTreatmentKind.FurLining => DamageType.Fire | DamageType.Electric,
            ArmorTreatmentKind.GossamerLining => DamageType.Slash
                | DamageType.Pierce
                | DamageType.Bludgeon
                | DamageType.Acid
                | DamageType.Cold
                | DamageType.Fire
                | DamageType.Electric,
            _ => DamageType.Undef,
        };
    }

    public static string GetName(ArmorTreatmentKind kind)
    {
        return kind switch
        {
            ArmorTreatmentKind.TemperingCompound => "Tempering Compound",
            ArmorTreatmentKind.HideDubbin => "Hide Dubbin",
            ArmorTreatmentKind.StalkersDubbin => "Stalker's Dubbin",
            ArmorTreatmentKind.HuntersWraps => "Hunter's Wraps",
            ArmorTreatmentKind.GossamerLining => "Gossamer Lining",
            ArmorTreatmentKind.SpikedPlating => "Spiked Plating",
            ArmorTreatmentKind.QuenchedSteel => "Quenched Steel",
            ArmorTreatmentKind.JewelersPolish => "Jeweler's Polish",
            _ => "Fur Lining",
        };
    }

    public static string GetDamageTypesText(ArmorTreatmentKind kind)
    {
        return kind switch
        {
            ArmorTreatmentKind.TemperingCompound => "slashing, piercing and bludgeoning",
            ArmorTreatmentKind.HideDubbin => "acid and cold",
            ArmorTreatmentKind.GossamerLining => "every damage type",
            _ => "fire and lightning",
        };
    }

    /// <summary>
    /// The share of a piece's own protection a treatment adds (0.10 = 10%)
    /// </summary>
    public static double BonusPercent => PropertyManager.GetDouble("armor_treatment_bonus").Item;

    private static string PercentText => $"{Math.Round(BonusPercent * 100)}%";

    /// <summary>
    /// Gossamer Lining: the share of a piece's own protection it adds against every damage type
    /// </summary>
    public const double GossamerBonusPercent = 0.04;

    /// <summary>
    /// Stalker's Dubbin: Deception per treated worn piece
    /// </summary>
    public const int StalkersDeceptionPerPiece = 5;

    /// <summary>
    /// Hunter's Wraps: damage taken from the attuned creature type, less per treated worn piece
    /// </summary>
    public const double HuntersDamageReductionPerPiece = 0.02;

    /// <summary>
    /// Spiked Plating: share of melee damage taken that's reflected, per treated worn piece
    /// </summary>
    public const double SpikedReflectPerPiece = 0.015;

    /// <summary>
    /// Quenched Steel: critical damage resistance rating per treated worn piece
    /// </summary>
    public const int QuenchedCritResistPerPiece = 2;

    /// <summary>
    /// Jeweler's Polish: damage rating per polished worn piece of jewelry
    /// </summary>
    public const int PolishDamageRatingPerPiece = 1;

    /// <summary>
    /// The share of a piece's own protection the treatment adds against the damage types it covers
    /// </summary>
    public static double GetBonusPercent(ArmorTreatmentKind kind, double basicBonusPercent)
    {
        return kind == ArmorTreatmentKind.GossamerLining ? GossamerBonusPercent : basicBonusPercent;
    }

    /// <summary>
    /// The number of worn pieces with this treatment still on
    /// </summary>
    public static int CountWorn(Creature wearer, ArmorTreatmentKind kind, double? now = null)
    {
        if (wearer is not Player player)
        {
            return 0;
        }

        var time = now ?? Time.GetUnixTime();
        var count = 0;

        foreach (var item in player.EquippedObjects.Values)
        {
            if (item.GetProperty(PropertyInt.ArmorTreatmentKind) == (int)kind && GetActiveTreatment(item, time).Kind == kind)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>
    /// Hunter's Wraps: attunes the worn pieces that aren't attuned yet to the attacker's creature type
    /// </summary>
    public static void OnWearerDamaged(Player wearer, Creature attacker)
    {
        if (wearer == null || attacker == null || attacker is Player || attacker.CreatureType == null)
        {
            return;
        }

        var now = Time.GetUnixTime();

        foreach (var item in wearer.EquippedObjects.Values)
        {
            if (
                item.GetProperty(PropertyInt.ArmorTreatmentKind) == (int)ArmorTreatmentKind.HuntersWraps
                && item.GetProperty(PropertyInt.CraftAttunedCreatureType) == null
                && GetActiveTreatment(item, now).Kind == ArmorTreatmentKind.HuntersWraps
            )
            {
                item.SetProperty(PropertyInt.CraftAttunedCreatureType, (int)attacker.CreatureType.Value);
                _log.Debug("[CRAFTEFFECT] {Player} Hunter's Wraps on {Item} attune to {Type}", wearer.Name, item.Name, attacker.CreatureType.Value);

                wearer.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"Your {item.Name}'s Hunter's Wraps attune to {attacker.CreatureType.Value}.",
                        ChatMessageType.Craft
                    )
                );
            }
        }
    }

    /// <summary>
    /// Hunter's Wraps: the damage multiplier against an attacker of the attuned creature type
    /// </summary>
    public static float GetHuntersWrapsMod(Creature wearer, Creature attacker)
    {
        if (wearer is not Player player || attacker == null || attacker is Player || attacker.CreatureType == null)
        {
            return 1.0f;
        }

        var now = Time.GetUnixTime();
        var count = 0;

        foreach (var item in player.EquippedObjects.Values)
        {
            if (
                item.GetProperty(PropertyInt.ArmorTreatmentKind) == (int)ArmorTreatmentKind.HuntersWraps
                && item.GetProperty(PropertyInt.CraftAttunedCreatureType) == (int)attacker.CreatureType.Value
                && GetActiveTreatment(item, now).Kind == ArmorTreatmentKind.HuntersWraps
            )
            {
                count++;
            }
        }

        return (float)Math.Max(0.5, 1.0 - HuntersDamageReductionPerPiece * count);
    }

    /// <summary>
    /// Armor that can take a treatment: anything with an armor level except shields, whose protection isn't read per damage type
    /// </summary>
    public static bool IsTreatable(WorldObject target)
    {
        return target != null && (target.ArmorLevel ?? 0) > 0 && !target.IsShield && target is not Creature;
    }

    /// <summary>
    /// The treatment still on this armor, if any, and how long it has left
    /// </summary>
    public static (ArmorTreatmentKind? Kind, double SecondsLeft) GetActiveTreatment(WorldObject armor, double? now = null)
    {
        var kind = GetKind(armor);
        var expiration = armor?.GetProperty(PropertyFloat.ArmorTreatmentExpiration);

        if (kind == null || expiration == null)
        {
            return (null, 0);
        }

        var secondsLeft = expiration.Value - (now ?? Time.GetUnixTime());

        return secondsLeft > 0 ? (kind, secondsLeft) : (null, 0);
    }

    /// <summary>
    /// What the treatment adds to this piece's resistance against the damage type, on top of its own ArmorModVs value
    /// </summary>
    /// <param name="baseResistance">The piece's ArmorModVs value for the damage type</param>
    public static double GetResistanceBonus(WorldObject armor, DamageType damageType, double baseResistance)
    {
        // the server property is only read when a treatment applies, so untreated armor costs nothing per hit
        if (baseResistance <= 0)
        {
            return 0;
        }

        var (kind, _) = GetActiveTreatment(armor);

        if (kind == null || (GetDamageTypes(kind.Value) & damageType) == 0)
        {
            return 0;
        }

        return baseResistance * (kind == ArmorTreatmentKind.GossamerLining ? GossamerBonusPercent : BonusPercent);
    }

    /// <summary>
    /// What the treatment adds to this piece's resistance, for a given bonus share
    /// </summary>
    public static double GetResistanceBonus(WorldObject armor, DamageType damageType, double baseResistance, double bonusPercent, double? now = null)
    {
        if (baseResistance <= 0 || !Covers(armor, damageType, now))
        {
            return 0;
        }

        return baseResistance * GetBonusPercent(GetActiveTreatment(armor, now).Kind.Value, bonusPercent);
    }

    /// <summary>
    /// True while a treatment on this armor protects against the damage type
    /// </summary>
    public static bool Covers(WorldObject armor, DamageType damageType, double? now = null)
    {
        var (kind, _) = GetActiveTreatment(armor, now);

        return kind != null && (GetDamageTypes(kind.Value) & damageType) != 0;
    }

    /// <summary>
    /// Why the treatment can't go on this item, or null if it can
    /// </summary>
    /// <summary>
    /// The items a treatment can go on: jewelry for Jeweler's Polish, armor for the rest
    /// </summary>
    public static bool IsTreatable(ArmorTreatmentKind kind, WorldObject target)
    {
        if (kind == ArmorTreatmentKind.JewelersPolish)
        {
            return target != null && target.ItemType == ItemType.Jewelry && target is not Creature;
        }

        return IsTreatable(target);
    }

    public static string GetTargetError(ArmorTreatmentKind kind, WorldObject source, WorldObject target)
    {
        if (kind == ArmorTreatmentKind.JewelersPolish && !IsTreatable(kind, target))
        {
            return $"{GetName(kind)} can only be used on jewelry, or on yourself to polish the jewelry you wear.";
        }

        if (!IsTreatable(kind, target))
        {
            return $"{GetName(kind)} can only be used on armor, or on yourself to treat the armor you wear.";
        }

        var maxWieldReq = ArmorPatch.GetMaxWieldReq(source);

        if (maxWieldReq.HasValue && !ArmorPatch.CanPatch(ArmorPatch.GetTargetWieldReq(target), maxWieldReq.Value))
        {
            return $"The {target.NameWithMaterial} is too fine for {source.Name}. It can only be used on armor with a wield requirement of {maxWieldReq.Value} or less.";
        }

        return null;
    }

    /// <summary>
    /// The question to ask before treating one piece, or null if nothing would be replaced
    /// </summary>
    public static string GetConfirmQuestion(ArmorTreatmentKind kind, WorldObject source, WorldObject target, double now)
    {
        var (active, secondsLeft) = GetActiveTreatment(target, now);

        if (active == null)
        {
            return null;
        }

        if (active == kind)
        {
            return $"The {target.NameWithMaterial} is still treated for {FormatTime(secondsLeft)}. Using the {source.Name} starts its hour again.";
        }

        return $"The {target.NameWithMaterial} has {GetName(active.Value)} for {FormatTime(secondsLeft)} more. The {source.Name} replaces it.";
    }

    /// <summary>
    /// The worn pieces a treatment used on yourself would cover: armor that fits under the item's wield cap
    /// and doesn't carry a different treatment
    /// </summary>
    public static List<WorldObject> GetWornTargets(ArmorTreatmentKind kind, WorldObject source, IEnumerable<WorldObject> worn, double now)
    {
        return worn.Where(item =>
                GetTargetError(kind, source, item) == null
                && GetActiveTreatment(item, now).Kind is var active
                && (active == null || active == kind)
            )
            .OrderBy(item => item.Guid.Full)
            .ToList();
    }

    public override void HandleActionUseOnTarget(Player player, WorldObject target)
    {
        UseObjectOnTarget(player, this, target);
    }

    private static void SendCraftMessage(Player player, string message)
    {
        player.Session.Network.EnqueueSend(new GameMessageSystemChat(message, ChatMessageType.Craft));
        player.SendUseDoneEvent();
    }

    public static void UseObjectOnTarget(Player player, WorldObject source, WorldObject target, bool confirmed = false)
    {
        if (player.IsBusy)
        {
            player.SendUseDoneEvent(WeenieError.YoureTooBusy);
            return;
        }

        var kind = GetKind(source);

        if (kind == null || player.FindObject(source.Guid.Full, Player.SearchLocations.MyInventory) == null)
        {
            player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
            return;
        }

        var now = Time.GetUnixTime();
        List<WorldObject> targets;

        if (target == player)
        {
            var allWorn = GetWornTargets(kind.Value, source, player.EquippedObjects.Values, now);

            if (allWorn.Count == 0)
            {
                SendCraftMessage(
                    player,
                    $"Nothing you wear can take {GetName(kind.Value)}: it needs an item with a wield requirement of {ArmorPatch.GetMaxWieldReq(source) ?? 0} or less, without a different treatment."
                );
                return;
            }

            var stackSize = source.StackSize ?? 1;
            targets = allWorn.Take(stackSize).ToList();

            if (!confirmed)
            {
                var count = targets.Count == 1 ? "1 worn piece" : $"{targets.Count} worn pieces";
                var used = targets.Count == 1 ? $"1 {source.Name}" : $"{targets.Count} {source.PluralName ?? source.Name + "s"}";
                var shortText = targets.Count < allWorn.Count ? $" You have enough for {targets.Count} of the {allWorn.Count} pieces that can take it." : "";

                Ask(player, source, target, $"Treat {count} with {GetName(kind.Value)}, using {used}?{shortText}");
                return;
            }
        }
        else
        {
            // worn armor can be treated too: its protection is read from it on every hit
            if (!RecipeManager.VerifyUse(player, source, target))
            {
                player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
                return;
            }

            var targetError = GetTargetError(kind.Value, source, target);

            if (targetError != null)
            {
                SendCraftMessage(player, targetError);
                return;
            }

            var question = GetConfirmQuestion(kind.Value, source, target, now);

            if (!confirmed && question != null)
            {
                Ask(player, source, target, question);
                return;
            }

            targets = [target];
        }

        var actionChain = new ActionChain();
        var animTime = 0.0f;

        player.IsBusy = true;

        if (player.CombatMode != CombatMode.NonCombat)
        {
            var stanceTime = player.SetCombatMode(CombatMode.NonCombat);
            actionChain.AddDelaySeconds(stanceTime);

            animTime += stanceTime;
        }

        animTime += player.EnqueueMotion(actionChain, MotionCommand.ClapHands);

        actionChain.AddAction(
            player,
            () =>
            {
                var applyTime = Time.GetUnixTime();

                foreach (var piece in targets)
                {
                    Apply(piece, kind.Value, applyTime);
                    player.EnqueueBroadcast(new GameMessageUpdateObject(piece));
                }

                player.TryConsumeFromInventoryWithNetworking(source, targets.Count);

                var what = targets.Count == 1 ? $"the {targets[0].NameWithMaterial}" : $"{targets.Count} of the pieces you wear";

                player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"You treat {what} with {GetName(kind.Value)}. {GetEffectText(kind.Value)} for the next hour.",
                        ChatMessageType.Craft
                    )
                );
            }
        );

        player.EnqueueMotion(actionChain, MotionCommand.Ready);

        actionChain.AddAction(
            player,
            () =>
            {
                // ends the use on the client, or its cursor stays in the hourglass
                player.SendUseDoneEvent();
                player.IsBusy = false;
            }
        );

        actionChain.EnqueueChain();

        player.NextUseTime = DateTime.UtcNow.AddSeconds(animTime);
    }

    private static void Ask(Player player, WorldObject source, WorldObject target, string question)
    {
        if (
            !player.ConfirmationManager.EnqueueSend(
                new Confirmation_CraftInteration(player.Guid, source.Guid, target.Guid),
                question
            )
        )
        {
            player.SendUseDoneEvent(WeenieError.ConfirmationInProgress);
        }
        else
        {
            player.SendUseDoneEvent();
        }
    }

    /// <summary>
    /// Puts the treatment on the armor for an hour, replacing any other
    /// </summary>
    public static void Apply(WorldObject target, ArmorTreatmentKind kind, double now)
    {
        target.SetProperty(PropertyInt.ArmorTreatmentKind, (int)kind);
        target.SetProperty(PropertyFloat.ArmorTreatmentExpiration, now + DurationSeconds);
        target.RemoveProperty(PropertyInt.CraftAttunedCreatureType);
    }

    public static string GetEffectText(ArmorTreatmentKind kind)
    {
        return kind switch
        {
            ArmorTreatmentKind.GossamerLining =>
                $"Its protection against every damage type rises {Math.Round(GossamerBonusPercent * 100)}%",
            ArmorTreatmentKind.StalkersDubbin => $"Wearing it gives +{StalkersDeceptionPerPiece} Deception",
            ArmorTreatmentKind.HuntersWraps =>
                $"It attunes to the first creature type that damages you, and you take {Math.Round(HuntersDamageReductionPerPiece * 100)}% less damage from that type",
            ArmorTreatmentKind.SpikedPlating =>
                $"It reflects {Math.Round(SpikedReflectPerPiece * 100, 1)}% of the melee damage you take back at the attacker",
            ArmorTreatmentKind.QuenchedSteel => $"Wearing it gives +{QuenchedCritResistPerPiece} critical damage resistance rating",
            ArmorTreatmentKind.JewelersPolish => $"Wearing it gives +{PolishDamageRatingPerPiece} damage rating",
            _ => $"Its protection against {GetDamageTypesText(kind)} rises {PercentText}",
        };
    }

    public static string FormatTime(double seconds)
    {
        return WeaponTreatment.FormatTime(seconds);
    }

    /// <summary>
    /// The treatment's entry for the appraisal's Additional Properties list and its Property Descriptions line,
    /// or null when the armor has no treatment
    /// </summary>
    public static (string Name, string Description)? GetAppraisalProperty(WorldObject armor, double? bonusPercent = null, double? now = null)
    {
        var (active, secondsLeft) = GetActiveTreatment(armor, now);

        if (active == null)
        {
            return null;
        }

        var name = GetName(active.Value);
        var percent = $"{Math.Round(GetBonusPercent(active.Value, bonusPercent ?? BonusPercent) * 100)}%";

        if (GetDamageTypes(active.Value) == DamageType.Undef)
        {
            var attuned = armor.GetProperty(PropertyInt.CraftAttunedCreatureType);
            var attunedText = active == ArmorTreatmentKind.HuntersWraps
                ? attuned != null ? $" Attuned to {(CreatureType)attuned.Value}." : " Not attuned yet."
                : "";

            return (name, $"~ {name}: {GetEffectText(active.Value)}.{attunedText} Wears off in {FormatTime(secondsLeft)}.\n");
        }

        return (
            name,
            $"~ {name}: Raises this piece's protection against {GetDamageTypesText(active.Value)} by {percent} of its own value. "
                + $"Wears off in {FormatTime(secondsLeft)}.\n"
        );
    }
}
