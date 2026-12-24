using System;
using System.Text.RegularExpressions;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Factories;
using ACE.Server.Entity.Actions;
using ACE.Server.Managers;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.WorldObjects;

/// <summary>
/// The tradeable armor crafts, set by PropertyInt.ArmorCraftKind. Armor takes only one of them.
/// </summary>
public enum ArmorCraftKind
{
    /// <summary>
    /// Leatherworking. Missing ArmorCraftKind also means Padding: the old Armor Reinforcements became Armor Padding.
    /// </summary>
    Padding = 1,

    /// <summary>
    /// Armorsmithing
    /// </summary>
    Reinforcement = 2,

    /// <summary>
    /// Weaving
    /// </summary>
    Weave = 3,

    /// <summary>
    /// Leatherworking unique craft: lighter armor, no armor level
    /// </summary>
    Featherweight = 4,

    /// <summary>
    /// Weaving unique craft, on armor with ward: spells cost less mana while it's worn, no ward
    /// </summary>
    Spellweave = 5,

    /// <summary>
    /// Armorsmithing unique craft, on shields: more armor, no resource penalty
    /// </summary>
    ShieldBoss = 6,

    /// <summary>
    /// Armorsmithing unique craft: much more armor, a bigger resource penalty and more burden
    /// </summary>
    Bulwark = 7,
}

/// <summary>
/// What one armor craft does to a piece of armor.
/// </summary>
/// <param name="ArmorLevel">Armor level added</param>
/// <param name="WardLevel">Ward level added</param>
/// <param name="ResourcePenalty">Change to the armor's stamina/mana cost penalty (0.01 = 1%)</param>
public readonly record struct ArmorCraftEffect(
    int ArmorLevel,
    int WardLevel,
    double ResourcePenalty,
    double BurdenPercent = 0,
    double ManaCostReduction = 0
);

/// <summary>
/// Armor Padding (Leatherworking), Armor Reinforcement (Armorsmithing) and Arcane Weave (Weaving).
/// </summary>
public class ArmorPatch : Stackable
{
    /// <summary>
    /// A new biota be created taking all of its values from weenie.
    /// </summary>
    public ArmorPatch(Weenie weenie, ObjectGuid guid)
        : base(weenie, guid)
    {
        SetEphemeralValues();
    }

    /// <summary>
    /// Restore a WorldObject from the database.
    /// </summary>
    public ArmorPatch(Biota biota)
        : base(biota)
    {
        SetEphemeralValues();
    }

    private void SetEphemeralValues() { }

    /// <summary>
    /// Share of the armor's base (untinkered) armor level added by Padding
    /// </summary>
    public const double PaddingArmorPercent = 0.05;

    /// <summary>
    /// Share of the armor's base (untinkered) armor level added by Reinforcement
    /// </summary>
    public const double ReinforcementArmorPercent = 0.15;

    /// <summary>
    /// Share of the armor's base (untinkered) ward level added by Arcane Weave
    /// </summary>
    public const double WeaveWardPercent = 0.10;

    /// <summary>
    /// Change to the stamina/mana cost penalty per armor slot: Padding and Featherweight Padding take this off,
    /// Reinforcement adds it.
    /// The penalty can go below zero.
    /// </summary>
    public const double ResourcePenaltyPerSlot = 0.01;

    /// <summary>
    /// Featherweight Padding: share of the armor's burden it takes away
    /// </summary>
    public const double FeatherweightBurdenPercent = -0.25;

    /// <summary>
    /// Spellweave: spell mana cost reduction per armor slot of the worn piece
    /// </summary>
    public const double SpellweaveManaPerSlot = 0.02;

    /// <summary>
    /// Shield Boss: share of the shield's base armor level it adds
    /// </summary>
    public const double ShieldBossArmorPercent = 0.25;

    /// <summary>
    /// Bulwark Plating: share of base armor level it adds, resource penalty per armor slot, and extra burden
    /// </summary>
    public const double BulwarkArmorPercent = 0.30;

    public const double BulwarkResourcePenaltyPerSlot = 0.03;

    public const double BulwarkBurdenPercent = 0.20;

    public static ArmorCraftKind GetKind(WorldObject patch)
    {
        var kind = patch.GetProperty(PropertyInt.ArmorCraftKind);

        return kind is >= (int)ArmorCraftKind.Padding and <= (int)ArmorCraftKind.Bulwark
            ? (ArmorCraftKind)kind.Value
            : ArmorCraftKind.Padding;
    }

    public static string GetCraftName(ArmorCraftKind kind)
    {
        return kind switch
        {
            ArmorCraftKind.Reinforcement => "Armor Reinforcement",
            ArmorCraftKind.Weave => "Arcane Weave",
            ArmorCraftKind.Featherweight => "Featherweight Padding",
            ArmorCraftKind.Spellweave => "Spellweave",
            ArmorCraftKind.ShieldBoss => "Shield Boss",
            ArmorCraftKind.Bulwark => "Bulwark Plating",
            _ => "Armor Padding",
        };
    }

    public static ArmorCraftEffect GetEffect(ArmorCraftKind kind, int baseArmor, int baseWard, int armorSlots)
    {
        armorSlots = Math.Max(1, armorSlots);

        return kind switch
        {
            ArmorCraftKind.Reinforcement => new ArmorCraftEffect(
                GetPercentBonus(baseArmor, ReinforcementArmorPercent),
                0,
                ResourcePenaltyPerSlot * armorSlots
            ),
            ArmorCraftKind.Weave => new ArmorCraftEffect(0, GetPercentBonus(baseWard, WeaveWardPercent), 0),
            ArmorCraftKind.Featherweight => new ArmorCraftEffect(
                0,
                0,
                -ResourcePenaltyPerSlot * armorSlots,
                FeatherweightBurdenPercent
            ),
            ArmorCraftKind.Spellweave => new ArmorCraftEffect(0, 0, 0, 0, SpellweaveManaPerSlot * armorSlots),
            ArmorCraftKind.ShieldBoss => new ArmorCraftEffect(GetPercentBonus(baseArmor, ShieldBossArmorPercent), 0, 0),
            ArmorCraftKind.Bulwark => new ArmorCraftEffect(
                GetPercentBonus(baseArmor, BulwarkArmorPercent),
                0,
                BulwarkResourcePenaltyPerSlot * armorSlots,
                BulwarkBurdenPercent
            ),
            _ => new ArmorCraftEffect(
                GetPercentBonus(baseArmor, PaddingArmorPercent),
                0,
                -ResourcePenaltyPerSlot * armorSlots
            ),
        };
    }

    public static ArmorCraftEffect GetEffect(ArmorCraftKind kind, WorldObject target)
    {
        // without the modification it already has, which this one would replace
        var baseArmor = target.BaseArmor is > 0 ? target.BaseArmor.Value : (target.ArmorLevel ?? 0) - (target.ArmorPatchAmount ?? 0);
        var baseWard = target.BaseWard is > 0 ? target.BaseWard.Value : (target.WardLevel ?? 0) - (target.WardPatchAmount ?? 0);

        return GetEffect(kind, baseArmor, baseWard, target.ArmorSlots ?? 1);
    }

    /// <summary>
    /// percent of baseValue, rounded, and never less than 1
    /// </summary>
    public static int GetPercentBonus(int baseValue, double percent)
    {
        return Math.Max(1, (int)Math.Round(baseValue * percent, MidpointRounding.AwayFromZero));
    }

    public static void BroadcastArmorPatch(Player player, string sourceName, WorldObject target, int patchesConsumed)
    {
        var text =
            patchesConsumed > 1
                ? $"{player.Name} applies {patchesConsumed} {sourceName}s to the {target.NameWithMaterial}."
                : $"{player.Name} applies an {sourceName} to the {target.NameWithMaterial}.";

        player.EnqueueBroadcast(
            new GameMessageSystemChat(text, ChatMessageType.Craft),
            LocalBroadcastRange,
            ChatMessageType.Craft
        );

        _log.Debug($"[ArmorPatch] {player.Name} {sourceName} to the {target.NameWithMaterial}.");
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

        if (!RecipeManager.VerifyUse(player, source, target, true) || target.Workmanship == null)
        {
            player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
            return;
        }

        if (DestabilizedLootForge.TryBlockFurtherAlteration(player, target))
        {
            return;
        }

        var maxWieldReq = GetMaxWieldReq(source);

        if (!maxWieldReq.HasValue)
        {
            return;
        }

        var kind = GetKind(source);
        var craftName = GetCraftName(kind);
        var targetArmorSlots = target.ArmorSlots ?? 1;
        var patchStackSize = source.StackSize ?? 1;

        if (target.ArmorLevel < 1)
        {
            SendCraftMessage(player, $"{craftName}s can only be applied to vestments with innate armor level.");
            return;
        }

        if (kind == ArmorCraftKind.Weave && (target.WardLevel ?? 0) < 1)
        {
            SendCraftMessage(player, $"An {craftName} can only be woven into armor with innate ward.");
            return;
        }

        if (kind == ArmorCraftKind.Spellweave && (target.WardLevel ?? 0) < 1)
        {
            SendCraftMessage(player, $"{craftName} can only be woven into armor with innate ward.");
            return;
        }

        if (kind == ArmorCraftKind.ShieldBoss && !target.IsShield)
        {
            SendCraftMessage(player, $"A {craftName} can only be fitted to a shield.");
            return;
        }

        // armor from before the crafts recorded their kind has an old flat amount, so any craft can replace that
        if (target.ArmorCraftApplied == true && target.GetProperty(PropertyInt.ArmorCraftKind) == (int)kind)
        {
            SendCraftMessage(player, $"The {target.NameWithMaterial} already has {GetCraftName(kind)}.");
            return;
        }

        var twinSettingError = WeaponTreatment.GetTwinSettingRemovalError(target);

        if (twinSettingError != null)
        {
            SendCraftMessage(player, twinSettingError);
            return;
        }

        if (target.CurrentWieldedLocation != null)
        {
            SendCraftMessage(player, $"You must take off the {target.NameWithMaterial} first.");
            return;
        }

        if (!CanPatch(GetTargetWieldReq(target), maxWieldReq.Value))
        {
            SendCraftMessage(
                player,
                $"The {target.NameWithMaterial} is too fine for a {source.Name}. It can only be applied to armor with a wield requirement of {maxWieldReq.Value} or less."
            );
            return;
        }

        if (patchStackSize < targetArmorSlots)
        {
            SendCraftMessage(
                player,
                $"You need {targetArmorSlots} {source.PluralName ?? source.Name + "s"} for the {target.NameWithMaterial}."
            );
            return;
        }

        var effect = GetEffect(kind, target);

        if (!confirmed)
        {
            var plural = targetArmorSlots > 1 ? $"{targetArmorSlots} {source.PluralName ?? source.Name + "s"}" : $"a {source.Name}";

            if (
                !player.ConfirmationManager.EnqueueSend(
                    new Confirmation_CraftInteration(player.Guid, source.Guid, target.Guid),
                    $"Applying {plural} to {target.NameWithMaterial}: {DescribeEffect(effect)}.\n\n{GetReplaceWarning(target, craftName)}"
                )
            )
            {
                player.SendUseDoneEvent(WeenieError.ConfirmationInProgress);
            }
            else
            {
                player.SendUseDoneEvent();
            }

            return;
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
                Apply(target, kind, effect);

                player.EnqueueBroadcast(new GameMessageUpdateObject(target));

                player.TryConsumeFromInventoryWithNetworking(source, targetArmorSlots);
                BroadcastArmorPatch(player, craftName, target, targetArmorSlots);
            }
        );

        player.EnqueueMotion(actionChain, MotionCommand.Ready);

        actionChain.AddAction(
            player,
            () =>
            {
                player.IsBusy = false;
            }
        );

        actionChain.EnqueueChain();

        player.NextUseTime = DateTime.UtcNow.AddSeconds(animTime);
    }

    /// <summary>
    /// What the question before applying a craft says about the modification it replaces
    /// </summary>
    public static string GetReplaceWarning(WorldObject target, string craftName)
    {
        if (target.GetProperty(PropertyBool.TwinSetting) == true)
        {
            return $"WARNING: The {target.NameWithMaterial} has a Twin Setting. The {craftName} replaces it: the Twin Setting and its extra jewel socket are lost.";
        }

        if (target.ArmorCraftApplied == true)
        {
            var current = GetCraftName(GetKind(target));

            return $"WARNING: The {target.NameWithMaterial} has {current}. The {craftName} replaces it, and the {current} is lost.";
        }

        return "Armor holds one permanent modification at a time.";
    }

    /// <summary>
    /// Takes the armor modification off, with everything it changed. Does nothing to armor without one.
    /// </summary>
    public static void Remove(WorldObject target)
    {
        if (target.ArmorCraftApplied != true)
        {
            return;
        }

        if (target.ArmorPatchAmount != null)
        {
            target.ArmorLevel = Math.Max(0, (target.ArmorLevel ?? 0) - target.ArmorPatchAmount.Value);
            target.ArmorPatchAmount = null;
        }

        if (target.WardPatchAmount != null)
        {
            target.WardLevel = Math.Max(0, (target.WardLevel ?? 0) - target.WardPatchAmount.Value);
            target.WardPatchAmount = null;
        }

        if (target.ArmorResourcePenaltyPatch != null)
        {
            var penalty = (target.ArmorResourcePenalty ?? 0) - target.ArmorResourcePenaltyPatch.Value;
            target.ArmorResourcePenalty = Math.Abs(penalty) < 1e-6 ? null : penalty;
            target.ArmorResourcePenaltyPatch = null;
        }

        var burdenPercent = GetEffect(GetKind(target), 0, 0, 1).BurdenPercent;

        if (burdenPercent != 0 && (target.EncumbranceVal ?? 0) > 0)
        {
            target.EncumbranceVal = Math.Max(1, (int)Math.Round(target.EncumbranceVal.Value / (1 + burdenPercent)));
        }

        target.RemoveProperty(PropertyInt.ArmorCraftKind);
        target.ArmorCraftApplied = null;

        if (target.LongDesc != null)
        {
            var longDesc = AppliedText.Replace(target.LongDesc, "");
            target.LongDesc = longDesc.Length > 0 ? longDesc : null;
        }
    }

    /// <summary>
    /// The line Apply adds to the item's description, in each wording it has had
    /// </summary>
    private static readonly Regex AppliedText = new(
        @"\n\nThis item has [^\n]*?(?: and cannot (?:receive another|be reinforced again|take another [^\n]*?)|, which another permanent modification would replace)\.",
        RegexOptions.Compiled
    );

    /// <summary>
    /// Puts the craft's effect on the armor in place of any other permanent modification, and records it, so reverting
    /// tinkers can keep it and another craft can replace it.
    /// </summary>
    public static void Apply(WorldObject target, ArmorCraftKind kind, ArmorCraftEffect effect)
    {
        Remove(target);
        WeaponTreatment.RemoveTwinSetting(target);

        if (effect.ArmorLevel != 0)
        {
            target.ArmorLevel += effect.ArmorLevel;
            target.ArmorPatchAmount = effect.ArmorLevel;
        }

        if (effect.WardLevel != 0)
        {
            target.WardLevel = (target.WardLevel ?? 0) + effect.WardLevel;
            target.WardPatchAmount = effect.WardLevel;
        }

        if (effect.ResourcePenalty != 0)
        {
            target.ArmorResourcePenalty = (target.ArmorResourcePenalty ?? 0) + effect.ResourcePenalty;
            target.ArmorResourcePenaltyPatch = effect.ResourcePenalty;
        }

        if (effect.BurdenPercent != 0 && (target.EncumbranceVal ?? 0) > 0)
        {
            target.EncumbranceVal = Math.Max(1, (int)Math.Round(target.EncumbranceVal.Value * (1 + effect.BurdenPercent)));
        }

        target.SetProperty(PropertyInt.ArmorCraftKind, (int)kind);
        target.ArmorCraftApplied = true;
        target.LongDesc += $"\n\nThis item has {GetAppliedText(kind)}, which another permanent modification would replace.";
    }

    private static string GetAppliedText(ArmorCraftKind kind)
    {
        return kind switch
        {
            ArmorCraftKind.Reinforcement => "been reinforced",
            ArmorCraftKind.Weave => "an Arcane Weave",
            ArmorCraftKind.Featherweight => "Featherweight Padding",
            ArmorCraftKind.Spellweave => "a Spellweave",
            ArmorCraftKind.ShieldBoss => "a Shield Boss",
            ArmorCraftKind.Bulwark => "Bulwark Plating",
            _ => "been padded",
        };
    }

    public static string DescribeEffect(ArmorCraftEffect effect)
    {
        var parts = new System.Collections.Generic.List<string>();

        if (effect.ArmorLevel != 0)
        {
            parts.Add($"armor level +{effect.ArmorLevel}");
        }

        if (effect.WardLevel != 0)
        {
            parts.Add($"ward level +{effect.WardLevel}");
        }

        if (effect.ResourcePenalty != 0)
        {
            var sign = effect.ResourcePenalty > 0 ? "+" : "-";
            parts.Add($"stamina/mana cost penalty {sign}{Math.Round(Math.Abs(effect.ResourcePenalty) * 100, 1)}%");
        }

        if (effect.BurdenPercent != 0)
        {
            var sign = effect.BurdenPercent > 0 ? "+" : "-";
            parts.Add($"burden {sign}{Math.Round(Math.Abs(effect.BurdenPercent) * 100)}%");
        }

        if (effect.ManaCostReduction != 0)
        {
            parts.Add($"spell mana cost -{Math.Round(effect.ManaCostReduction * 100, 1)}% while worn");
        }

        return string.Join(", ", parts);
    }

    /// <summary>
    /// Spellweave: the spell mana cost multiplier from the worn armor that has one, 2% per armor slot
    /// </summary>
    public static float GetSpellweaveManaCostMod(Creature creature)
    {
        if (creature is not Player player)
        {
            return 1.0f;
        }

        var reduction = 0.0;

        foreach (var item in player.EquippedObjects.Values)
        {
            if (item.ArmorCraftApplied == true && item.GetProperty(PropertyInt.ArmorCraftKind) == (int)ArmorCraftKind.Spellweave)
            {
                reduction += SpellweaveManaPerSlot * Math.Max(1, item.ArmorSlots ?? 1);
            }
        }

        return (float)Math.Max(0.5, 1.0 - reduction);
    }

    /// <summary>
    /// The highest wield requirement of the item this craft can go on. Patches from before the patch rework only carry
    /// their old flat armor amount, so that amount stands for its quality.
    /// </summary>
    public static int? GetMaxWieldReq(WorldObject patch)
    {
        var maxWieldReq = patch.GetProperty(PropertyInt.CraftMaxWieldReq);
        if (maxWieldReq.HasValue)
        {
            return maxWieldReq;
        }

        return patch.ArmorPatchAmount switch
        {
            null => null,
            <= 25 => 125,
            <= 50 => 200,
            <= 100 => 230,
            _ => 270,
        };
    }

    /// <summary>
    /// The item's wield requirement: its attribute requirement for loot armor, otherwise the requirement of its tier.
    /// </summary>
    public static int GetTargetWieldReq(WorldObject target)
    {
        if (target.WieldRequirements == WieldRequirement.RawAttrib && target.WieldDifficulty is > 0)
        {
            return target.WieldDifficulty.Value;
        }

        return target.Tier is >= 0 ? LootGenerationFactory.GetWieldDifficultyPerTier(target.Tier.Value) : 0;
    }

    public static bool CanPatch(int targetWieldReq, int maxWieldReq)
    {
        return targetWieldReq <= maxWieldReq;
    }
}
