using System;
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
    /// Blacksmithing
    /// </summary>
    Reinforcement = 2,

    /// <summary>
    /// Weaving
    /// </summary>
    Weave = 3,
}

/// <summary>
/// What one armor craft does to a piece of armor.
/// </summary>
/// <param name="ArmorLevel">Armor level added</param>
/// <param name="WardLevel">Ward level added</param>
/// <param name="ResourcePenalty">Change to the armor's stamina/mana cost penalty (0.01 = 1%)</param>
public readonly record struct ArmorCraftEffect(int ArmorLevel, int WardLevel, double ResourcePenalty);

/// <summary>
/// Armor Padding (Leatherworking), Armor Reinforcement (Blacksmithing) and Arcane Weave (Weaving).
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
    /// Change to the stamina/mana cost penalty per armor slot: Padding takes this off, Reinforcement adds it.
    /// The penalty can go below zero.
    /// </summary>
    public const double ResourcePenaltyPerSlot = 0.01;

    public static ArmorCraftKind GetKind(WorldObject patch)
    {
        var kind = patch.GetProperty(PropertyInt.ArmorCraftKind);

        return kind is >= (int)ArmorCraftKind.Padding and <= (int)ArmorCraftKind.Weave
            ? (ArmorCraftKind)kind.Value
            : ArmorCraftKind.Padding;
    }

    public static string GetCraftName(ArmorCraftKind kind)
    {
        return kind switch
        {
            ArmorCraftKind.Reinforcement => "Armor Reinforcement",
            ArmorCraftKind.Weave => "Arcane Weave",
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
            _ => new ArmorCraftEffect(
                GetPercentBonus(baseArmor, PaddingArmorPercent),
                0,
                -ResourcePenaltyPerSlot * armorSlots
            ),
        };
    }

    public static ArmorCraftEffect GetEffect(ArmorCraftKind kind, WorldObject target)
    {
        var baseArmor = target.BaseArmor is > 0 ? target.BaseArmor.Value : target.ArmorLevel ?? 0;
        var baseWard = target.BaseWard is > 0 ? target.BaseWard.Value : target.WardLevel ?? 0;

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

        if (target.ArmorCraftApplied == true)
        {
            SendCraftMessage(
                player,
                $"The {target.NameWithMaterial} already has padding, a reinforcement or a weave, and can't take another."
            );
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
                    $"Applying {plural} to {target.NameWithMaterial}: {DescribeEffect(effect)}. Armor can only take one padding, reinforcement or weave."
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
    /// Puts the craft's effect on the armor and records it, so reverting tinkers can keep it.
    /// </summary>
    public static void Apply(WorldObject target, ArmorCraftKind kind, ArmorCraftEffect effect)
    {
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

        target.SetProperty(PropertyInt.ArmorCraftKind, (int)kind);
        target.ArmorCraftApplied = true;
        target.LongDesc += $"\n\nThis item has {GetAppliedText(kind)} and cannot take another padding, reinforcement or weave.";
    }

    private static string GetAppliedText(ArmorCraftKind kind)
    {
        return kind switch
        {
            ArmorCraftKind.Reinforcement => "been reinforced",
            ArmorCraftKind.Weave => "an Arcane Weave",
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

        return string.Join(", ", parts);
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

        return target.Tier is > 0 ? LootGenerationFactory.GetWieldDifficultyPerTier(target.Tier.Value) : 0;
    }

    public static bool CanPatch(int targetWieldReq, int maxWieldReq)
    {
        return targetWieldReq <= maxWieldReq;
    }
}
