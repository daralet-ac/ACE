using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using ACE.Common;
using ACE.Entity;
using ACE.Entity.Enum;
using MT = ACE.Entity.Enum.MaterialType;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Factories;
using ACE.Server.Managers;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.WorldObjects.Entity;

namespace ACE.Server.WorldObjects;

public class Salvage : Stackable
{
    // Per-tink amounts. Quest item mutation bakes a full set of these into quest gear, which can't be
    // tinkered, so changing one here changes quest gear too. Since the 2026-12-19 tinker rework (TinkerEffects) Iron,
    // Silver, Pyreal, Green Garnet and Lavender Jade no longer give these amounts to players' tinkers: the Iron, Silver,
    // Green Garnet and Lavender Jade values stay as quest gear's baseline, and the Pyreal ones are what old tinker logs
    // are migrated with (TierPowerMigration). Mahogany's is still both.
    public const double IronTinkPercent = 0.075; // of the untinkered Damage or Armor Level
    public const double IronTinkWeaponTimePercent = 0.05; // of the untinkered WeaponTime
    public const double MahoganyTinkPercent = 0.075; // of the untinkered Damage modifier (GetModTinkBonus)
    public const double GreenGarnetTinkPercent = 0.075; // of the untinkered Elemental Damage modifier
    public const double LavenderJadeTinkPercent = 0.075; // of the untinkered Restoration modifier
    // ward tinks add a share of the untinkered Ward Level (BaseWard), as armor tinks do of the Armor Level, so they
    // keep pace with ward as it doubles every tier
    public const double SilverTinkWardPercent = 0.05;
    public const double PyrealTinkWardPercent = 0.03;
    public const double PyrealTinkArmorPercent = 0.03; // of the untinkered Armor Level
    public const double WhiteJadeTinkWardPercent = 0.03;

    /// <summary>
    /// What one ward tink adds: a share of the untinkered Ward Level (BaseWard, or the current Ward Level if the item
    /// has no snapshot), but never less than 1
    /// </summary>
    public static int GetWardTinkBonus(WorldObject target, double percent)
    {
        return Math.Max(1, (int)((target.BaseWard ?? target.WardLevel ?? 0) * percent));
    }

    /// <summary>
    /// What one percentage tink on a launcher or caster mod adds: a share of the untinkered mod, as Iron adds a share
    /// of the untinkered Damage, so it keeps pace with the mod as it grows with tier. A mod under 1.0, or a missing
    /// Base snapshot, counts as 1.0, so a tink never adds less than the flat amount it used to.
    /// </summary>
    public static double GetModTinkBonus(double? baseMod, double percent)
    {
        return percent * Math.Max(1.0, baseMod ?? 0.0);
    }

    /// <summary>
    /// A mod tink's bonus in the percentage points the appraisal panel shows, e.g. 0.351 -> "35.1%".
    /// </summary>
    public static string FormatModTinkBonus(double bonus)
    {
        return $"{(bonus * 100).ToString("0.#", CultureInfo.InvariantCulture)}%";
    }

    /// <summary>
    /// A new biota be created taking all of its values from weenie.
    /// </summary>
    public Salvage(Weenie weenie, ObjectGuid guid)
        : base(weenie, guid)
    {
        SetEphemeralValues();
    }

    /// <summary>
    /// Restore a WorldObject from the database.
    /// </summary>
    public Salvage(Biota biota)
        : base(biota)
    {
        SetEphemeralValues();
    }

    private void SetEphemeralValues()
    {
        TargetType = (TargetType ?? ItemType.None) | ItemType.Misc;

        // the client only lets a gem be used on the types it lists; stacks made before jewelry imbues don't list jewelry
        if (JewelryImbues.IsJewelryImbueGem(MaterialType))
        {
            TargetType |= ItemType.Jewelry;
        }
    }

    public override void HandleActionUseOnTarget(Player player, WorldObject target)
    {
        UseObjectOnTarget(player, this, target);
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

        if (!ForgeStageDisplay.IsAllowedStage(target, ForgeStage.Stable))
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    "That item must be stable before it can be altered.",
                    ChatMessageType.Craft
                )
            );
            player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
            return;
        }

        // bags from before salvage stacked convert when their owner logs in
        if (SalvageStacks.IsLegacyBag(source) || SalvageStacks.IsLegacyBag(target))
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    "That's an old bag of salvage. It becomes a stack of salvage the next time you log in.",
                    ChatMessageType.Broadcast
                )
            );
            player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
            return;
        }

        var foolproof = SalvageStacks.IsFoolproof(source);
        var combineSalvage = false;
        var upgradeCombine = false;

        if (target is { WeenieType: WeenieType.Salvage })
        {
            if (source.Guid == target.Guid)
            {
                player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
                return;
            }

            // combining would turn one kind into the other
            if (foolproof != SalvageStacks.IsFoolproof(target))
            {
                player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        "Foolproof salvage can't be combined with ordinary salvage.",
                        ChatMessageType.Broadcast
                    )
                );
                player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
                return;
            }

            if (source.MaterialType != target.MaterialType)
            {
                player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"Salvage must be the same material to combine it.",
                        ChatMessageType.Broadcast
                    )
                );
                player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
                return;
            }

            var sourceWork = SalvageStacks.GetTier(source);
            var targetWork = SalvageStacks.GetTier(target);
            var targetSpace = (target.MaxStackSize ?? 1) - (target.StackSize ?? 1);

            if (sourceWork == targetWork - 1)
            {
                upgradeCombine = true;

                var unitsGained = Math.Min((source.StackSize ?? 1) / 2, targetSpace);

                if (unitsGained < 1)
                {
                    player.Session.Network.EnqueueSend(new GameMessageSystemChat(
                        targetSpace < 1
                            ? "That stack of salvage is full."
                            : "You need at least 2 units of source salvage to upgrade.",
                        ChatMessageType.Broadcast));
                    player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
                    return;
                }
            }
            else if (sourceWork != targetWork)
            {
                player.Session.Network.EnqueueSend(new GameMessageSystemChat(
                    $"Salvage must have matching workmanship to combine, or the source must be exactly one tier lower to upgrade.",
                    ChatMessageType.Broadcast));
                player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
                return;
            }
            else if (targetSpace < 1)
            {
                player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"That stack of salvage is full.",
                        ChatMessageType.Broadcast
                    )
                );
                player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
                return;
            }

            combineSalvage = true;
        }

        var message = "";

        // Sigil Trinkets take only Gearcrafting's gems: no other tinkers, and no weapon or armor imbues
        if (!combineSalvage && target is SigilTrinket && !TrinketTinkering.IsTrinketMaterial(source.MaterialType))
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"The {target.Name} can only be tinkered with {TrinketTinkering.MaterialNames}, using Gearcrafting.",
                    ChatMessageType.Broadcast
                )
            );
            player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
            return;
        }

        // Gearcrafting's imbue gems are imbues on Sigil Trinkets (and are turned away from anything else further on)
        var isImbue = IsImbueSource(source.MaterialType)
            || (target is SigilTrinket && TrinketTinkering.IsTrinketImbue(source.MaterialType));

        // check workmanship max
        if (!combineSalvage && !isImbue && target.NumTimesTinkered >= target.Workmanship)
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"The {target.Name} can only be tinkered {target.Workmanship} times!",
                    ChatMessageType.Broadcast
                )
            );
            player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
            return;
        }

        // imbue materials can only be applied to a fully tinkered item
        if (!combineSalvage && isImbue && target.NumTimesTinkered < target.Workmanship)
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"The {target.Name} must be fully tinkered before it can be imbued.",
                    ChatMessageType.Broadcast
                )
            );
            player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
            return;
        }

        // check salvage units
        var salvageCost = GetSalvageCost(source, target);

        var units = salvageCost == 1 ? "unit" : "units";
        if (!combineSalvage && (source.StackSize ?? 1) < salvageCost)
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"You require at least {salvageCost} {units} of {source?.MaterialType} to tinker the {target?.Name}.",
                    ChatMessageType.Broadcast
                )
            );
            player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
            return;
        }


        // verify player has skill trained + that salvage type can be used on target
        var useableType = false;

        if (!combineSalvage && source.MaterialType == null)
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"Something went wrong. Please notify an admin.",
                    ChatMessageType.System
                )
            );
            player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);

            _log.Error("UseObjectOnTarget() - source.MaterialType for {Source} is null. Aborting craft.", source);

            return;
        }


        if (TinkeringTarget.TryGetValue(source.MaterialType, out var tinkeringSkill) && !combineSalvage)
        {
            if (IsImbueSource(source.MaterialType))
            {
                tinkeringSkill = GetOffensiveImbuingSkill(target);
            }
            else
            {
                // Brass and Silver: Weaponsmithing on weapons, Armorsmithing on Heavy armor
                tinkeringSkill = TinkerEffects.SkillFor(tinkeringSkill, source.MaterialType.Value, target);
            }

            var skill = player.GetCreatureSkill(tinkeringSkill);

            if (!foolproof && skill.AdvancementClass < SkillAdvancementClass.Trained && PropertyManager.GetBool("bypass_crafting_checks").Item == false)
            {
                player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"You are not trained in {skill.Skill.ToSentence()}.",
                        ChatMessageType.Broadcast
                    )
                );
                player.SendUseDoneEvent();
                return;
            }

            useableType = CheckTinkerType(player, source, target, tinkeringSkill);
        }

        if (!combineSalvage && !useableType)
        {
            player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
            return;
        }

        // Offensive imbue limit: 1 per weapon/caster/jewelry, 1 per armor piece
        if (!combineSalvage && IsImbueSource(source.MaterialType))
        {
            if (target.ItemType == ItemType.Armor || target.ItemType == ItemType.Clothing)
            {
                if (HasArmorDefenseImbue(target))
                {
                    player.Session.Network.EnqueueSend(new GameMessageSystemChat(
                        "The armor has already been imbued.", ChatMessageType.Broadcast));
                    player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
                    return;
                }
            }
            else if (target.ItemType == ItemType.Jewelry)
            {
                if (JewelryImbues.GetImbue(target) != JewelryImbue.None)
                {
                    player.Session.Network.EnqueueSend(new GameMessageSystemChat(
                        $"The {target.Name} has already been imbued.", ChatMessageType.Broadcast));
                    player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
                    return;
                }
            }
            else
            {
                const uint offensiveFlags = (uint)(
                    ImbuedEffectType.CriticalStrike |
                    ImbuedEffectType.CripplingBlow  |
                    ImbuedEffectType.ArmorRending   |
                    ImbuedEffectType.WardRending);
                if (((uint)target.GetImbuedEffects() & offensiveFlags) != 0)
                {
                    player.Session.Network.EnqueueSend(new GameMessageSystemChat(
                        "This item has already been imbued.", ChatMessageType.Broadcast));
                    player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
                    return;
                }
            }
        }

        var salvageWorkmanship = source.Workmanship ?? 1;
        var itemWorkmanship = target.Workmanship ?? 1;

        // base difficulty - ranges from 0 to 180
        var baseDifficulty = itemWorkmanship * 20.0f - 20;

        // workmanship mod - ranges from -180 to +180
        var workmanshipMod = (salvageWorkmanship - itemWorkmanship) * 20.0f;

        // attempt mod - ranges from 1.1 to 2.0
        var attemptNum = Math.Clamp(target.NumTimesTinkered + 1, 1, 10);
        var attemptMod = attemptNum * 0.1f + 1.0;

        var difficulty = (int)Math.Round((baseDifficulty - workmanshipMod) * attemptMod);
        var craftingXpDifficulty = baseDifficulty * attemptMod;


        // roll skill check
        var creatureSkill = player.GetCreatureSkill(tinkeringSkill);
        var successChance = SkillCheck.GetSkillChance((int)creatureSkill.Current, difficulty);


        if (PropertyManager.GetBool("bypass_crafting_checks").Item || combineSalvage || foolproof)
        {
            successChance = 1.0f;
        }

        var percent = (int)(successChance * 100);

        var craftingXpString = !foolproof && creatureSkill.Current < craftingXpDifficulty + 50 ? "will" : "will not";

        var costString = foolproof ? "won't use up any salvage" : $"will require {salvageCost} {units} of salvage";

        message =
            $"You determine that you have a {percent} percent chance to succeed and {costString}.\n\n" +
            $"This craft {craftingXpString} award xp towards your {tinkeringSkill}.";


        if (combineSalvage)
        {
            var targetWork = SalvageStacks.GetTier(target);
            var targetSpace = (target.MaxStackSize ?? 1) - (target.StackSize ?? 1);

            if (upgradeCombine)
            {
                var unitsGained = Math.Min((source.StackSize ?? 1) / 2, targetSpace);
                var unitsConsumed = unitsGained * 2;

                message = $"Combining will add {unitsGained} units to the workmanship {targetWork} stack, " +
                          $"consuming {unitsConsumed} units from the workmanship {SalvageStacks.GetTier(source)} stack. Would you like to proceed?";
            }
            else
            {
                var moved = Math.Min(source.StackSize ?? 1, targetSpace);

                message = $"Combining this salvage will produce {(target.StackSize ?? 1) + moved} units of workmanship {targetWork}. Would you like to proceed?";
            }
        }

        if (!confirmed)
        {
            if (
                !player.ConfirmationManager.EnqueueSend(
                    new Confirmation_CraftInteration(player.Guid, source.Guid, target.Guid),
                    message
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
                if (combineSalvage)
                {
                    if (upgradeCombine)
                    {
                        UpgradeSalvage(player, source, target);
                    }
                    else
                    {
                        CombineSalvage(player, source, target);
                    }
                }
                else
                {
                    HandleTinkering(
                        player,
                        source,
                        target,
                        successChance,
                        (int)craftingXpDifficulty,
                        creatureSkill,
                        tinkeringSkill
                    );
                }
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

    private static void CombineSalvage(Player player, WorldObject source, WorldObject target)
    {
        if (source is null || target is null)
        {
            return;
        }

        // the same as dragging one stack onto the other
        var moved = Math.Min(source.StackSize ?? 1, (target.MaxStackSize ?? 1) - (target.StackSize ?? 1));

        if (moved < 1 || !player.TryAdjustSalvageStack(target, moved))
        {
            return;
        }

        player.TryConsumeFromInventoryWithNetworking(source, moved);

        player.Session.Network.EnqueueSend(
            new GameMessageSystemChat(
                $"You combine the salvage into a stack of {target.StackSize ?? 1} units.",
                ChatMessageType.Broadcast
            )
        );
    }

    private static void UpgradeSalvage(Player player, WorldObject source, WorldObject target)
    {
        if (source is null || target is null)
        {
            return;
        }

        var targetWork = SalvageStacks.GetTier(target);
        var sourceUnits = source.StackSize ?? 1;
        var unitsGained = Math.Min(sourceUnits / 2, (target.MaxStackSize ?? 1) - (target.StackSize ?? 1));
        var unitsConsumed = unitsGained * 2;

        if (unitsGained < 1 || !player.TryAdjustSalvageStack(target, unitsGained))
        {
            return;
        }

        player.TryConsumeFromInventoryWithNetworking(source, unitsConsumed);

        var remaining = sourceUnits - unitsConsumed;

        player.Session.Network.EnqueueSend(new GameMessageSystemChat(
            $"You add {unitsGained} units to the workmanship {targetWork} stack, consuming {unitsConsumed} units. "
                + (remaining > 0 ? $"{remaining} units remain in the source stack." : "The source stack is used up."),
            ChatMessageType.Broadcast));
    }

    public static bool CheckTinkerType(Player player, WorldObject source, WorldObject target, Skill tinkeringSkill)
    {
        // Gearcrafting's stones go on Sigil Trinkets, and Sigil Trinkets take nothing else
        if (target is SigilTrinket sigilTrinket)
        {
            if (tinkeringSkill != Skill.Gearcrafting || source.MaterialType == null)
            {
                return false;
            }

            var whyNot = TrinketTinkering.WhyNot(sigilTrinket, source.MaterialType.Value);

            if (whyNot != null)
            {
                player.Session.Network.EnqueueSend(new GameMessageSystemChat(whyNot, ChatMessageType.Broadcast));
                return false;
            }

            return true;
        }

        if (tinkeringSkill == Skill.Gearcrafting)
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"{RecipeManager.GetMaterialName(source.MaterialType ?? ACE.Entity.Enum.MaterialType.Unknown)} can only be applied to Sigil Trinkets.",
                    ChatMessageType.Broadcast
                )
            );
            return false;
        }

        // the rending gems imbue weapons only
        if (IsWeaponOnlyImbueSource(source.MaterialType))
        {
            return target.ItemType == ItemType.MeleeWeapon
                || target.ItemType == ItemType.MissileWeapon
                || target.ItemType == ItemType.Caster
                || target.WeenieType == WeenieType.Missile
                || target.WeenieType == WeenieType.MissileLauncher;
        }

        var material = source.MaterialType ?? ACE.Entity.Enum.MaterialType.Unknown;

        // imbues: tinkeringSkill is the item's own skill here (GetOffensiveImbuingSkill)
        if (ImbueSalvage.Contains(material))
        {
            if (
                target.ItemType == ItemType.MeleeWeapon
                || target.ItemType == ItemType.MissileWeapon
                || target.ItemType == ItemType.Caster
            )
            {
                return true;
            }

            return tinkeringSkill switch
            {
                Skill.Armorsmithing => target.ArmorWeightClass == (int)ACE.Entity.Enum.ArmorWeightClass.Heavy,
                Skill.Leatherworking => target.ArmorWeightClass == (int)ACE.Entity.Enum.ArmorWeightClass.Light,
                Skill.Weaving => target.ArmorWeightClass == (int)ACE.Entity.Enum.ArmorWeightClass.Cloth && target.ArmorLevel > 0,
                Skill.Jewelcrafting => target.ItemType == ItemType.Jewelry,
                _ => false,
            };
        }

        // Weaponsmithing's metals tinker melee and thrown weapons; Armorsmithing's metals tinker Heavy armor (Brass and
        // Silver are both, by SkillFor).
        if (tinkeringSkill == Skill.Weaponsmithing && TinkerEffects.IsWeaponMetal(material))
        {
            return target.ItemType == ItemType.MeleeWeapon || target.WeenieType == WeenieType.Missile;
        }

        if (tinkeringSkill == Skill.Armorsmithing && TinkerEffects.IsArmorMetal(material))
        {
            return target.ArmorWeightClass == (int)ACE.Entity.Enum.ArmorWeightClass.Heavy;
        }

        if (tinkeringSkill == Skill.Jewelcrafting && target.ItemType == ItemType.Jewelry)
        {
            return true;
        }

        // Leatherworking tinkers Light armor only; Weaving tinkers Cloth armor (with innate armor) only.
        if (tinkeringSkill == Skill.Leatherworking && TinkerEffects.IsArmorSalvage(material))
        {
            return target.ArmorWeightClass == (int)ACE.Entity.Enum.ArmorWeightClass.Light;
        }

        if (tinkeringSkill == Skill.Weaving && TinkerEffects.IsArmorSalvage(material))
        {
            return target.ArmorWeightClass == (int)ACE.Entity.Enum.ArmorWeightClass.Cloth && target.ArmorLevel > 0;
        }

        if (tinkeringSkill == Skill.Woodworking && TinkerEffects.IsWood(material))
        {
            return target.WeenieType == WeenieType.MissileLauncher;
        }

        // casters
        if (target.ItemType == ItemType.Caster && TinkerEffects.IsCasterGem(material))
        {
            return TinkerEffects.CanTinkerCaster(target, material);
        }

        return false;
    }

    public static void HandleTinkering(
        Player player,
        WorldObject source,
        WorldObject target,
        double successChance,
        int difficulty,
        CreatureSkill skill,
        Skill tinkeringSkill
    )
    {
        var armorSlots = 1;

        if (target.ArmorWeightClass != null)
        {
            if (target.ArmorSlots != null)
            {
                armorSlots = (int)target.ArmorSlots;
            }
        }

        var successAmount = "";
        var success = ThreadSafeRandom.Next(0.0f, 1.0f) < successChance;

        if (success && target is SigilTrinket tinkeredTrinket && TrinketTinkering.IsTrinketMaterial(source.MaterialType))
        {
            successAmount = TrinketTinkering.Apply(tinkeredTrinket, source.MaterialType.Value);
        }
        else if (success && target.ItemType == ItemType.Jewelry && JewelryImbues.IsJewelryImbueGem(source.MaterialType))
        {
            successAmount = JewelryImbues.Apply(target, source.MaterialType.Value);
        }
        else if (success)
        {
            switch (source.MaterialType)
            {
                // Brass and Silver: Heavy armor or a weapon
                case MT.Brass:
                case MT.Silver:
                    successAmount = TinkerEffects.TinkersAsArmor(source.MaterialType.Value, target)
                        ? TinkerEffects.TinkerArmor(target, source.MaterialType.Value, armorSlots)
                        : TinkerEffects.TinkerWeapon(target, source.MaterialType.Value);
                    break;

                // Weaponsmithing: melee and thrown weapons (TinkerEffects)
                case MT.Iron:
                case MT.Copper:
                case MT.Pyreal:
                    successAmount = TinkerEffects.TinkerWeapon(target, source.MaterialType.Value);
                    break;

                // Armorsmithing (Heavy), Leatherworking (Light) and Weaving (Cloth) armor (TinkerEffects)
                case MT.Steel:
                case MT.Bronze:
                case MT.Gold:
                case MT.Leather:
                case MT.ArmoredilloHide:
                case MT.ReedSharkHide:
                case MT.GromnieHide:
                case MT.MattekarHide:
                case MT.Linen:
                case MT.Velvet:
                case MT.Silk:
                case MT.Wool:
                case MT.Satin:
                    successAmount = TinkerEffects.TinkerArmor(target, source.MaterialType.Value, armorSlots);
                    break;

                // Woodworking: missile launchers (TinkerEffects)
                case MT.Mahogany:
                case MT.Pine:
                case MT.Oak:
                case MT.Teak:
                case MT.Ebony:
                    successAmount = TinkerEffects.TinkerLauncher(target, source.MaterialType.Value);
                    break;

                // Spellcraft

                case ACE.Entity.Enum.MaterialType.Aquamarine:
                    target.ImbuedEffect = ImbuedEffectType.ColdRending;
                    target.IconUnderlayId = 0x06003353;
                    target.SetProperty(PropertyBool.AttuneOnEquip, true);
                    break;
                case ACE.Entity.Enum.MaterialType.BlackGarnet:
                    target.ImbuedEffect = ImbuedEffectType.PierceRending;
                    target.IconUnderlayId = 0x0600335B;
                    target.SetProperty(PropertyBool.AttuneOnEquip, true);
                    break;
                case ACE.Entity.Enum.MaterialType.BlackOpal:
                    if (target.ItemType == ItemType.Armor || target.ItemType == ItemType.Clothing)
                    {
                        target.ImbuedEffect = ImbuedEffectType.ReducedCriticalHitChance;
                        target.IconUnderlayId = 0x06003358;
                        successAmount = "imbuing it with Critical Resistance";
                    }
                    else
                    {
                        target.ImbuedEffect = ImbuedEffectType.CriticalStrike;
                        target.IconUnderlayId = 0x06003358;
                        successAmount = "imbuing it with Critical Strike";
                    }
                    target.SetProperty(PropertyBool.AttuneOnEquip, true);
                    break;
                case ACE.Entity.Enum.MaterialType.Emerald:
                    target.ImbuedEffect = ImbuedEffectType.AcidRending;
                    target.IconUnderlayId = 0x06003355;
                    target.SetProperty(PropertyBool.AttuneOnEquip, true);
                    break;
                case ACE.Entity.Enum.MaterialType.FireOpal:
                    if (target.ItemType == ItemType.Armor || target.ItemType == ItemType.Clothing)
                    {
                        target.ImbuedEffect = ImbuedEffectType.ReducedCriticalDamageTaken;
                        target.IconUnderlayId = 0x06003357;
                        successAmount = "imbuing it with Critical Damage Resistance";
                    }
                    else
                    {
                        target.ImbuedEffect = ImbuedEffectType.CripplingBlow;
                        target.IconUnderlayId = 0x06003357;
                        successAmount = "imbuing it with Crippling Blow";
                    }
                    target.SetProperty(PropertyBool.AttuneOnEquip, true);
                    break;

                case ACE.Entity.Enum.MaterialType.ImperialTopaz:
                    target.ImbuedEffect = ImbuedEffectType.SlashRending;
                    target.IconUnderlayId = 0x0600335C;
                    target.SetProperty(PropertyBool.AttuneOnEquip, true);
                    break;
                case ACE.Entity.Enum.MaterialType.Jet:
                    target.ImbuedEffect = ImbuedEffectType.ElectricRending;
                    target.IconUnderlayId = 0x06003354;
                    target.SetProperty(PropertyBool.AttuneOnEquip, true);
                    break;
                case ACE.Entity.Enum.MaterialType.RedGarnet:
                    target.ImbuedEffect = ImbuedEffectType.FireRending;
                    target.IconUnderlayId = 0x06003359;
                    target.SetProperty(PropertyBool.AttuneOnEquip, true);
                    break;
                case ACE.Entity.Enum.MaterialType.Sunstone:
                    if (target.ItemType == ItemType.Armor || target.ItemType == ItemType.Clothing)
                    {
                        target.ImbuedEffect = ImbuedEffectType.ReducedPhysicalDamageTaken;
                        target.IconUnderlayId = 0x06003356;
                        successAmount = "imbuing it with Armor Tempering";
                    }
                    else
                    {
                        target.ImbuedEffect = ImbuedEffectType.ArmorRending;
                        target.IconUnderlayId = 0x06003356;
                        successAmount = "imbuing it with Armor Rending";
                    }
                    target.SetProperty(PropertyBool.AttuneOnEquip, true);
                    break;
                case ACE.Entity.Enum.MaterialType.Tourmaline:
                    if (target.ItemType == ItemType.Armor || target.ItemType == ItemType.Clothing)
                    {
                        target.ImbuedEffect = ImbuedEffectType.ReducedMagicalDamageTaken;
                        target.IconUnderlayId = 0x06003356;
                        successAmount = "imbuing it with Ward Tempering";
                    }
                    else
                    {
                        target.ImbuedEffect = ImbuedEffectType.WardRending;
                        target.IconUnderlayId = 0x06003356;
                        successAmount = "imbuing it with Ward Rending";
                    }
                    target.SetProperty(PropertyBool.AttuneOnEquip, true);
                    break;
                case ACE.Entity.Enum.MaterialType.WhiteSapphire:
                    target.ImbuedEffect = ImbuedEffectType.BludgeonRending;
                    target.IconUnderlayId = 0x0600335A;
                    target.SetProperty(PropertyBool.AttuneOnEquip, true);
                    break;

                // Spellcrafting: casters (TinkerEffects)
                case MT.GreenGarnet:
                case MT.LavenderJade:
                case MT.Malachite:
                case MT.Amethyst:
                case MT.Opal:
                    successAmount = TinkerEffects.TinkerCaster(target, source.MaterialType.Value);
                    break;

                // Jewelcrafting

                case MT.Carnelian:
                case MT.LapisLazuli:
                case MT.Onyx:
                case MT.Citrine:
                case MT.Moonstone:
                    successAmount = TinkerEffects.TinkerJewelry(target, source.MaterialType.Value);
                    break;
                case ACE.Entity.Enum.MaterialType.WhiteJade:
                {
                    var wardBonus = GetWardTinkBonus(target, WhiteJadeTinkWardPercent);
                    target.WardLevel += wardBonus;
                    successAmount = $"raising its Ward Level by {wardBonus}";
                    break;
                }

                /*   case ACE.Entity.Enum.MaterialType.Agate:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;
                   case ACE.Entity.Enum.MaterialType.Amber:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;
                   case ACE.Entity.Enum.MaterialType.Azurite:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;
                   case ACE.Entity.Enum.MaterialType.Bloodstone:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;
                   case ACE.Entity.Enum.MaterialType.Carnelian:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;
                   case ACE.Entity.Enum.MaterialType.Citrine:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;
                   case ACE.Entity.Enum.MaterialType.Diamond:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;
                   case ACE.Entity.Enum.MaterialType.GreenJade:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;
                   case ACE.Entity.Enum.MaterialType.Hematite:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;
                   case ACE.Entity.Enum.MaterialType.LapisLazuli:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;

                   case ACE.Entity.Enum.MaterialType.Onyx:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;

                   case ACE.Entity.Enum.MaterialType.Peridot:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;
                   case ACE.Entity.Enum.MaterialType.RedJade:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;

                   case ACE.Entity.Enum.MaterialType.Ruby:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;
                   case ACE.Entity.Enum.MaterialType.Sapphire:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;

                   case ACE.Entity.Enum.MaterialType.SmokeyQuartz:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;
                   case ACE.Entity.Enum.MaterialType.TigerEye:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;
                   case ACE.Entity.Enum.MaterialType.Turquoise:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;

                   case ACE.Entity.Enum.MaterialType.WhiteQuartz:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;
                   case ACE.Entity.Enum.MaterialType.YellowGarnet:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;
                   case ACE.Entity.Enum.MaterialType.YellowTopaz:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;
                   case ACE.Entity.Enum.MaterialType.Zircon:
                       Console.WriteLine(Skill.ItemTinkering);
                       break;
                */
            }
        }

        if (!SalvageStacks.IsFoolproof(source))
        {
            Player.TryAwardCraftingXp(player, skill, tinkeringSkill, difficulty, armorSlots, CraftingXp.GetTinkerMod(source.MaterialType), fail: !success);
        }

        BroadcastTinkering(player, source, target, successChance, success, successAmount);
        TinkeringCleanup(player, source, target);
    }

    /// <summary>
    /// The units a tinker uses: the item's workmanship for each armor slot. Foolproof salvage is never used up.
    /// </summary>
    private static int GetSalvageCost(WorldObject source, WorldObject target)
    {
        if (SalvageStacks.IsFoolproof(source) || PropertyManager.GetBool("bypass_crafting_checks").Item)
        {
            return 0;
        }

        return (target.ItemWorkmanship ?? 1) * (target.ArmorSlots ?? 1);
    }

    public static void TinkeringCleanup(Player player, WorldObject source, WorldObject target)
    {
        // write to tinker log
        if (target.TinkerLog != null)
        {
            target.TinkerLog += ",";
        }

        target.TinkerLog += (uint?)source.MaterialType ?? source.WeenieClassId;
        target.NumTimesTinkered++;

        // update salvage bag structure
        var salvageCost = GetSalvageCost(source, target);

        var sourceUnits = source.StackSize ?? 1;

        if (salvageCost > 0 && sourceUnits >= salvageCost)
        {
            var materialName = RecipeManager.GetMaterialName(source.MaterialType ?? ACE.Entity.Enum.MaterialType.Unknown);

            player.TryConsumeFromInventoryWithNetworking(source, salvageCost);

            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"Your tinkering consumed {salvageCost} units of {materialName}. The {target.Name} has been tinkered {target.NumTimesTinkered} times.",
                    ChatMessageType.Broadcast
                )
            );

            if (sourceUnits == salvageCost)
            {
                player.Session.Network.EnqueueSend(new GameMessageSystemChat($"The {source.NameWithMaterial} is consumed.", ChatMessageType.Broadcast));
            }
        }

        if (SalvageStacks.IsFoolproof(source))
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"The {target.Name} has been tinkered {target.NumTimesTinkered} times.",
                    ChatMessageType.Broadcast
                )
            );
        }

        UpdateObj(player, target);
    }

    private static void UpdateObj(Player player, WorldObject obj)
    {
        player.EnqueueBroadcast(new GameMessageUpdateObject(obj));

        if (obj.CurrentWieldedLocation != null)
        {
            player.EnqueueBroadcast(new GameMessageObjDescEvent(player));
            return;
        }

        var invObj = player.FindObject(obj.Guid.Full, Player.SearchLocations.MyInventory);

        if (invObj != null)
        {
            player.MoveItemToFirstContainerSlot(obj);
        }
    }

    public static void BroadcastTinkering(
        Player player,
        WorldObject tool,
        WorldObject target,
        double chance,
        bool success,
        string successAmount
    )
    {
        var sourceName = Regex.Replace(tool.NameWithMaterial, @" \(\d+\)$", "");
        if (success)
        {
            player.EnqueueBroadcast(
                new GameMessageSystemChat(
                    $"{player.Name} successfully applies the {sourceName} (workmanship {(tool.Workmanship ?? 0):#.00}) to the {target.NameWithMaterial}, {successAmount}.",
                    ChatMessageType.Craft
                ),
                10f,
                ChatMessageType.Craft
            );
        }
        else
        {
            player.EnqueueBroadcast(
                new GameMessageSystemChat(
                    $"{player.Name} fails to apply the {sourceName} (workmanship {(tool.Workmanship ?? 0):#.00}) to the {target.NameWithMaterial}.",
                    ChatMessageType.Craft
                ),
                10f,
                ChatMessageType.Craft
            );
        }

        _log.Debug(
            $"[TINKERING] {player.Name} {(success ? "successfully applies" : "fails to apply")} the {sourceName} (workmanship {(tool.Workmanship ?? 0):#.00}) to the {target.NameWithMaterial}.{(!success ? " The target is destroyed." : "")} | Chance: {chance}"
        );
    }

    public static void ReverseTinkers(Player player, WorldObject target)
    {
        if (target.NumTimesTinkered >= 0)
        {
            RevertTinkeredStats(target);

            UpdateObj(player, target);

            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"You have successfully reverted all of the tinkering done to {RecipeManager.GetMaterialName(target.MaterialType ?? ACE.Entity.Enum.MaterialType.Unknown)} {target.Name}.",
                    ChatMessageType.Craft
                )
            );
        }
    }

    /// <summary>
    /// Puts back every stat tinkering changes, as the item had them before it was tinkered
    /// </summary>
    internal static void RevertTinkeredStats(WorldObject target)
    {
        if (target is SigilTrinket sigilTrinket)
        {
            TrinketTinkering.Revert(sigilTrinket);
        }

        if (target.WardLevel != null)
        {
            if (target.WardPatchAmount != null)
            {
                target.WardLevel = (target.BaseWard ?? 0) + target.WardPatchAmount;
            }
            else
            {
                target.WardLevel = target.BaseWard == 0 ? null : target.BaseWard;
            }
        }

        if (target.ArmorLevel != null)
        {
            if (target.ArmorPatchAmount != null)
            {
                target.ArmorLevel = target.BaseArmor + target.ArmorPatchAmount;
            }
            else
            {
                target.ArmorLevel = target.BaseArmor == 0 ? null : target.BaseArmor;
            }
        }

        if (target.Damage != null)
        {
            target.Damage = target.BaseDamage == 0 ? null : target.BaseDamage;
        }

        if (target.WeaponTime != null)
        {
            target.WeaponTime = target.BaseWeaponTime == 0 ? null : target.BaseWeaponTime;
        }

        if (target.ArmorWarMagicMod != null)
        {
            target.ArmorWarMagicMod = target.BaseArmorWarMagicMod == 0 ? null : target.BaseArmorWarMagicMod;
        }

        if (target.ArmorLifeMagicMod != null)
        {
            target.ArmorLifeMagicMod = target.BaseArmorLifeMagicMod == 0 ? null : target.BaseArmorLifeMagicMod;
        }

        if (target.ArmorMagicDefMod != null)
        {
            target.ArmorMagicDefMod = target.BaseArmorMagicDefMod == 0 ? null : target.BaseArmorMagicDefMod;
        }

        if (target.ArmorPhysicalDefMod != null)
        {
            target.ArmorPhysicalDefMod =
                target.BaseArmorPhysicalDefMod == 0 ? null : target.BaseArmorPhysicalDefMod;
        }

        if (target.ArmorMissileDefMod != null)
        {
            target.ArmorMissileDefMod = target.BaseArmorMissileDefMod == 0 ? null : target.BaseArmorMissileDefMod;
        }

        if (target.ArmorDualWieldMod != null)
        {
            target.ArmorDualWieldMod = target.BaseArmorDualWieldMod == 0 ? null : target.BaseArmorDualWieldMod;
        }

        if (target.ArmorRunMod != null)
        {
            target.ArmorRunMod = target.BaseArmorRunMod == 0 ? null : target.BaseArmorRunMod;
        }

        if (target.ArmorAttackMod != null)
        {
            target.ArmorAttackMod = target.BaseArmorAttackMod == 0 ? null : target.BaseArmorAttackMod;
        }

        if (target.ArmorHealthRegenMod != null)
        {
            target.ArmorHealthRegenMod =
                target.BaseArmorHealthRegenMod == 0 ? null : target.BaseArmorHealthRegenMod;
        }

        if (target.ArmorStaminaRegenMod != null)
        {
            target.ArmorStaminaRegenMod =
                target.BaseArmorStaminaRegenMod == 0 ? null : target.BaseArmorStaminaRegenMod;
        }

        if (target.ArmorManaRegenMod != null)
        {
            target.ArmorManaRegenMod = target.BaseArmorManaRegenMod == 0 ? null : target.BaseArmorManaRegenMod;
        }

        if (target.ArmorShieldMod != null)
        {
            target.ArmorShieldMod = target.BaseArmorShieldMod == 0 ? null : target.BaseArmorShieldMod;
        }

        if (target.ArmorPerceptionMod != null)
        {
            target.ArmorPerceptionMod = target.BaseArmorPerceptionMod == 0 ? null : target.BaseArmorPerceptionMod;
        }

        if (target.WeaponWarMagicMod != null)
        {
            target.WeaponWarMagicMod = target.BaseWeaponWarMagicMod == 0 ? null : target.BaseWeaponWarMagicMod;
        }

        if (target.WeaponLifeMagicMod != null)
        {
            target.WeaponLifeMagicMod = target.BaseWeaponLifeMagicMod == 0 ? null : target.BaseWeaponLifeMagicMod;
        }

        if (target.WeaponRestorationSpellsMod != null)
        {
            target.WeaponRestorationSpellsMod =
                target.BaseWeaponRestorationSpellsMod == 0 ? null : target.BaseWeaponRestorationSpellsMod;
        }

        if (target.ArmorHealthMod != null)
        {
            target.ArmorHealthMod = target.BaseArmorHealthMod == 0 ? null : target.BaseArmorHealthMod;
        }

        if (target.ArmorStaminaMod != null)
        {
            target.ArmorStaminaMod = target.BaseArmorStaminaMod == 0 ? null : target.BaseArmorStaminaMod;
        }

        if (target.ArmorManaMod != null)
        {
            target.ArmorManaMod = target.BaseArmorManaMod == 0 ? null : target.BaseArmorManaMod;
        }

        if (target.ArmorResourcePenaltyPatch != null)
        {
            target.ArmorResourcePenalty = (target.BaseArmorResourcePenalty ?? 0) + target.ArmorResourcePenaltyPatch;
        }
        else if (target.ArmorResourcePenalty != null)
        {
            target.ArmorResourcePenalty =
                target.BaseArmorResourcePenalty == 0 ? null : target.BaseArmorResourcePenalty;
        }

        if (target.ArmorDeceptionMod != null)
        {
            target.ArmorDeceptionMod = target.BaseArmorDeceptionMod == 0 ? null : target.BaseArmorDeceptionMod;
        }

        if (target.ArmorTwohandedCombatMod != null)
        {
            target.ArmorTwohandedCombatMod =
                target.BaseArmorTwohandedCombatMod == 0 ? null : target.BaseArmorTwohandedCombatMod;
        }

        if (target.WeaponPhysicalDefense != null)
        {
            target.WeaponPhysicalDefense =
                target.BaseWeaponPhysicalDefense == 0 ? null : target.BaseWeaponPhysicalDefense;
        }

        if (target.WeaponMagicalDefense != null)
        {
            target.WeaponMagicalDefense =
                target.BaseWeaponMagicalDefense == 0 ? null : target.BaseWeaponMagicalDefense;
        }

        if (target.WeaponOffense != null)
        {
            target.WeaponOffense = target.BaseWeaponOffense == 0 ? null : target.BaseWeaponOffense;
        }

        if (target.DamageMod != null)
        {
            target.DamageMod = target.BaseDamageMod == 0 ? null : target.BaseDamageMod;
        }

        if (target.ElementalDamageMod != null)
        {
            target.ElementalDamageMod = target.BaseElementalDamageMod == 0 ? null : target.BaseElementalDamageMod;
        }

        if (target.ManaConversionMod != null)
        {
            target.ManaConversionMod = target.BaseManaConversionMod == 0 ? null : target.BaseManaConversionMod;
        }

        if (target.ImbuedEffect > 0)
        {
            target.ImbuedEffect = 0;
        }

        target.RemoveProperty(PropertyInt.JewelryImbue);

        if (target.IconUnderlayId != null)
        {
            target.IconUnderlayId = null;
        }

        if (target.AllowedWielder != null)
        {
            target.AllowedWielder = null;
            target.CraftsmanName = null;
            target.RemoveProperty(PropertyBool.AccountAttuned);
        }

        target.NumTimesTinkered = 0;
        target.TinkerLog = "";
        target.LongDesc = $"{target.Name}";
    }

    public static List<string> WorkmanshipNames = new List<string>()
    {
        "Poorly crafted", // 1
        "Well-crafted", // 2
        "Finely crafted", // 3
        "Exquisitely crafted", // 4
        "Magnificent", // 5
        "Nearly flawless", // 6
        "Flawless", // 7
        "Utterly flawless", // 8
        "Incomparable", // 9
        "Priceless" // 10
    };

    public static List<MaterialType> ImbueSalvage = new List<MaterialType>
    {
        ACE.Entity.Enum.MaterialType.Aquamarine,
        ACE.Entity.Enum.MaterialType.BlackGarnet,
        ACE.Entity.Enum.MaterialType.BlackOpal,
        ACE.Entity.Enum.MaterialType.Emerald,
        ACE.Entity.Enum.MaterialType.FireOpal,
        ACE.Entity.Enum.MaterialType.ImperialTopaz,
        ACE.Entity.Enum.MaterialType.Jet,
        ACE.Entity.Enum.MaterialType.RedGarnet,
        ACE.Entity.Enum.MaterialType.Sunstone,
        ACE.Entity.Enum.MaterialType.Tourmaline,
        ACE.Entity.Enum.MaterialType.WhiteSapphire
    };

    private enum SalvageBagCategory
    {
        Metal = 0,
        Wood = 1,
        Gem = 2,
        ImbueGem = 3,
        Cloth = 4,
        Hide = 5,
        Ceramic = 6,
        Stone = 7,
    }

    private static readonly Dictionary<MT, SalvageBagCategory> MaterialCategories = BuildMaterialCategories();

    private static Dictionary<MT, SalvageBagCategory> BuildMaterialCategories()
    {
        return new Dictionary<MT, SalvageBagCategory>
        {
            { MT.Brass, SalvageBagCategory.Metal },
            { MT.Bronze, SalvageBagCategory.Metal },
            { MT.Copper, SalvageBagCategory.Metal },
            { MT.Gold, SalvageBagCategory.Metal },
            { MT.Iron, SalvageBagCategory.Metal },
            { MT.Pyreal, SalvageBagCategory.Metal },
            { MT.Silver, SalvageBagCategory.Metal },
            { MT.Steel, SalvageBagCategory.Metal },
            { MT.Ebony, SalvageBagCategory.Wood },
            { MT.Mahogany, SalvageBagCategory.Wood },
            { MT.Oak, SalvageBagCategory.Wood },
            { MT.Pine, SalvageBagCategory.Wood },
            { MT.Teak, SalvageBagCategory.Wood },
            { MT.Agate, SalvageBagCategory.Gem },
            { MT.Amber, SalvageBagCategory.Gem },
            { MT.Amethyst, SalvageBagCategory.Gem },
            { MT.Azurite, SalvageBagCategory.Gem },
            { MT.Bloodstone, SalvageBagCategory.Gem },
            { MT.Carnelian, SalvageBagCategory.Gem },
            { MT.Citrine, SalvageBagCategory.Gem },
            { MT.Diamond, SalvageBagCategory.Gem },
            { MT.GreenGarnet, SalvageBagCategory.Gem },
            { MT.GreenJade, SalvageBagCategory.Gem },
            { MT.Hematite, SalvageBagCategory.Gem },
            { MT.LapisLazuli, SalvageBagCategory.Gem },
            { MT.LavenderJade, SalvageBagCategory.Gem },
            { MT.Malachite, SalvageBagCategory.Gem },
            { MT.Moonstone, SalvageBagCategory.Gem },
            { MT.Onyx, SalvageBagCategory.Gem },
            { MT.Opal, SalvageBagCategory.Gem },
            { MT.Peridot, SalvageBagCategory.Gem },
            { MT.RedJade, SalvageBagCategory.Gem },
            { MT.RoseQuartz, SalvageBagCategory.Gem },
            { MT.Ruby, SalvageBagCategory.Gem },
            { MT.Sapphire, SalvageBagCategory.Gem },
            { MT.SmokeyQuartz, SalvageBagCategory.Gem },
            { MT.TigerEye, SalvageBagCategory.Gem },
            { MT.Turquoise, SalvageBagCategory.Gem },
            { MT.WhiteJade, SalvageBagCategory.Gem },
            { MT.WhiteQuartz, SalvageBagCategory.Gem },
            { MT.YellowGarnet, SalvageBagCategory.Gem },
            { MT.YellowTopaz, SalvageBagCategory.Gem },
            { MT.Zircon, SalvageBagCategory.Gem },
            { MT.Aquamarine, SalvageBagCategory.ImbueGem },
            { MT.BlackGarnet, SalvageBagCategory.ImbueGem },
            { MT.BlackOpal, SalvageBagCategory.ImbueGem },
            { MT.Emerald, SalvageBagCategory.ImbueGem },
            { MT.FireOpal, SalvageBagCategory.ImbueGem },
            { MT.ImperialTopaz, SalvageBagCategory.ImbueGem },
            { MT.Jet, SalvageBagCategory.ImbueGem },
            { MT.RedGarnet, SalvageBagCategory.ImbueGem },
            { MT.Sunstone, SalvageBagCategory.ImbueGem },
            { MT.Tourmaline, SalvageBagCategory.ImbueGem },
            { MT.WhiteSapphire, SalvageBagCategory.ImbueGem },
            { MT.Linen, SalvageBagCategory.Cloth },
            { MT.Satin, SalvageBagCategory.Cloth },
            { MT.Silk, SalvageBagCategory.Cloth },
            { MT.Velvet, SalvageBagCategory.Cloth },
            { MT.Wool, SalvageBagCategory.Cloth },
            { MT.Ivory, SalvageBagCategory.Hide },
            { MT.Leather, SalvageBagCategory.Hide },
            { MT.ArmoredilloHide, SalvageBagCategory.Hide },
            { MT.GromnieHide, SalvageBagCategory.Hide },
            { MT.ReedSharkHide, SalvageBagCategory.Hide },
            { MT.MattekarHide, SalvageBagCategory.Hide },
            { MT.Ceramic, SalvageBagCategory.Ceramic },
            { MT.Porcelain, SalvageBagCategory.Ceramic },
            { MT.Alabaster, SalvageBagCategory.Stone },
            { MT.Granite, SalvageBagCategory.Stone },
            { MT.Marble, SalvageBagCategory.Stone },
            { MT.Obsidian, SalvageBagCategory.Stone },
            { MT.Sandstone, SalvageBagCategory.Stone },
            { MT.Serpentine, SalvageBagCategory.Stone },
        };
    }

    public static uint GetSalvageBagIcon(MaterialType materialType, int workmanship)
    {
        if (!MaterialCategories.TryGetValue(materialType, out var category))
        {
            return 0x0600102C;
        }

        var index = Math.Clamp(workmanship, 1, 10) - 1;
        return (uint)(0x06009200 + ((int)category * 0x10) + index);
    }

    /// <summary>
    /// Re-derives a salvage bag's full icon composition (base icon, clothing palette, overlays)
    /// from its weenie template. A merge only mutates structure/workmanship on the existing bag
    /// object — it never re-runs WorldObjectFactory against it — so without this, a bag created
    /// before a content/icon fix stays stuck with whatever appearance it had at creation time.
    /// Uses per-property update messages (matching CorePlating.Integrate's pattern for live
    /// overlay changes) rather than relying on the generic GameMessageUpdateObject to pick these
    /// up, since that alone was not reliably refreshing the client's rendered icon.
    /// </summary>
    public static void RefreshSalvageBagIcon(Player player, WorldObject salvageBag, MaterialType materialType, int workmanship)
    {
        if (Player.MaterialSalvage.TryGetValue((int)materialType, out var wcid) && wcid != 0)
        {
            var reference = WorldObjectFactory.CreateNewWorldObject((uint)wcid);

            // only touch it if it's actually missing/stale — avoids needless network
            // spam on merges where the overlay is already correct
            if (salvageBag.IconOverlayId != reference.IconOverlayId)
            {
                player.UpdateProperty(salvageBag, PropertyDataId.ClothingBase, reference.ClothingBase);
                player.UpdateProperty(salvageBag, PropertyInt.PaletteTemplate, reference.PaletteTemplate);
                player.UpdateProperty(salvageBag, PropertyFloat.Shade, reference.Shade);
                player.UpdateProperty(salvageBag, PropertyDataId.IconOverlay, reference.IconOverlayId);
                player.UpdateProperty(salvageBag, PropertyDataId.IconOverlaySecondary, reference.IconOverlaySecondary);
            }
        }

        player.UpdateProperty(salvageBag, PropertyDataId.Icon, GetSalvageBagIcon(materialType, workmanship));
        salvageBag.IgnoreCloIcons = true;
        salvageBag.UiEffects = ACE.Entity.Enum.UiEffects.Frost;
    }

    /// <summary>
    /// Pours up to amount units from source into target, as /salvage combine and /bank combine do.
    /// Target's workmanship becomes the unit-weighted average of what it had and what it got,
    /// and both bags are renamed for their new size. Stops when target is full (MaxStructure, default 1000)
    /// or source is empty. Returns the units moved; the caller sends the updates and removes an empty source.
    /// </summary>
    public static int PourSalvageBag(WorldObject source, WorldObject target, int amount = int.MaxValue)
    {
        var sourceStruct = source.Structure ?? 0;
        var targetStruct = target.Structure ?? 0;
        var space = (target.MaxStructure ?? 1000) - targetStruct;

        var moved = Math.Min(amount, Math.Min(sourceStruct, space));
        if (moved <= 0)
        {
            return 0;
        }

        var sourceWork = source.Workmanship ?? 1.0;
        var targetWork = target.Workmanship ?? 1.0;
        var newWork = ((sourceWork * moved) + (targetWork * targetStruct)) / (targetStruct + moved);

        // the value goes with the units poured, so combining bags doesn't lose it
        var valueMoved = (int)((long)(source.Value ?? 0) * moved / sourceStruct);
        source.Value = (source.Value ?? 0) - valueMoved;
        target.Value = (target.Value ?? 0) + valueMoved;

        target.Workmanship = (float)Math.Round(newWork, 2);
        target.Structure = (ushort)(targetStruct + moved);
        target.Name = $"Salvage Wk{(int)(target.Workmanship ?? 1)} ({target.Structure})";

        source.Structure = (ushort)(sourceStruct - moved);
        source.Name = $"Salvage Wk{(int)(source.Workmanship ?? 1)} ({source.Structure})";

        return moved;
    }

    public static (int category, int materialType, int workmanship) GetSalvageBagSortKey(WorldObject bag)
    {
        var mat = (MT)(bag.GetProperty(ACE.Entity.Enum.Properties.PropertyInt.MaterialType) ?? 0);
        var category = MaterialCategories.TryGetValue(mat, out var cat) ? (int)cat : 99;
        return (category, (int)mat, (int)Math.Round(bag.Workmanship ?? 1));
    }

    public static Dictionary<MaterialType?, Skill> TinkeringTarget = new Dictionary<MaterialType?, Skill>
    {
        // Spellcrafting

        { ACE.Entity.Enum.MaterialType.Amethyst, Skill.Spellcrafting },
        { ACE.Entity.Enum.MaterialType.Aquamarine, Skill.Spellcrafting },
        { ACE.Entity.Enum.MaterialType.BlackGarnet, Skill.Spellcrafting },
        { ACE.Entity.Enum.MaterialType.BlackOpal, Skill.Spellcrafting },
        { ACE.Entity.Enum.MaterialType.Emerald, Skill.Spellcrafting },
        { ACE.Entity.Enum.MaterialType.FireOpal, Skill.Spellcrafting },
        { ACE.Entity.Enum.MaterialType.GreenGarnet, Skill.Spellcrafting },
        { ACE.Entity.Enum.MaterialType.ImperialTopaz, Skill.Spellcrafting },
        { ACE.Entity.Enum.MaterialType.Jet, Skill.Spellcrafting },
        { ACE.Entity.Enum.MaterialType.LavenderJade, Skill.Spellcrafting },
        { ACE.Entity.Enum.MaterialType.Malachite, Skill.Spellcrafting },
        { ACE.Entity.Enum.MaterialType.Opal, Skill.Spellcrafting },
        { ACE.Entity.Enum.MaterialType.RedGarnet, Skill.Spellcrafting },
        { ACE.Entity.Enum.MaterialType.Sunstone, Skill.Spellcrafting },
        { ACE.Entity.Enum.MaterialType.Tourmaline, Skill.Spellcrafting },
        { ACE.Entity.Enum.MaterialType.WhiteSapphire, Skill.Spellcrafting },
        // Jewelcrafting
        { ACE.Entity.Enum.MaterialType.Agate, Skill.Jewelcrafting },
        { ACE.Entity.Enum.MaterialType.Carnelian, Skill.Jewelcrafting },
        { ACE.Entity.Enum.MaterialType.RoseQuartz, Skill.Jewelcrafting },
        { ACE.Entity.Enum.MaterialType.LapisLazuli, Skill.Jewelcrafting },
        { ACE.Entity.Enum.MaterialType.Azurite, Skill.Jewelcrafting },
        { ACE.Entity.Enum.MaterialType.Citrine, Skill.Jewelcrafting },
        { ACE.Entity.Enum.MaterialType.GreenJade, Skill.Jewelcrafting },
        { ACE.Entity.Enum.MaterialType.Moonstone, Skill.Jewelcrafting },
        { ACE.Entity.Enum.MaterialType.Onyx, Skill.Jewelcrafting },
        { ACE.Entity.Enum.MaterialType.Peridot, Skill.Jewelcrafting },
        { ACE.Entity.Enum.MaterialType.RedJade, Skill.Jewelcrafting },
        { ACE.Entity.Enum.MaterialType.Serpentine, Skill.Jewelcrafting },
        { ACE.Entity.Enum.MaterialType.SmokeyQuartz, Skill.Jewelcrafting },
        { ACE.Entity.Enum.MaterialType.Turquoise, Skill.Jewelcrafting },
        { ACE.Entity.Enum.MaterialType.WhiteJade, Skill.Jewelcrafting },
        { ACE.Entity.Enum.MaterialType.WhiteQuartz, Skill.Jewelcrafting },
        { ACE.Entity.Enum.MaterialType.YellowGarnet, Skill.Jewelcrafting },
        { ACE.Entity.Enum.MaterialType.YellowTopaz, Skill.Jewelcrafting },
        { ACE.Entity.Enum.MaterialType.Zircon, Skill.Jewelcrafting },
        // Leatherworking (hides, Light armor) / Weaving (fabrics, Cloth armor)
        { ACE.Entity.Enum.MaterialType.Leather, Skill.Leatherworking },
        { ACE.Entity.Enum.MaterialType.ArmoredilloHide, Skill.Leatherworking },
        { ACE.Entity.Enum.MaterialType.GromnieHide, Skill.Leatherworking },
        { ACE.Entity.Enum.MaterialType.ReedSharkHide, Skill.Leatherworking },
        { ACE.Entity.Enum.MaterialType.MattekarHide, Skill.Leatherworking },
        { ACE.Entity.Enum.MaterialType.Linen, Skill.Weaving },
        { ACE.Entity.Enum.MaterialType.Satin, Skill.Weaving },
        { ACE.Entity.Enum.MaterialType.Silk, Skill.Weaving },
        { ACE.Entity.Enum.MaterialType.Velvet, Skill.Weaving },
        { ACE.Entity.Enum.MaterialType.Wool, Skill.Weaving },
        // Weaponsmithing (melee and thrown weapons) / Armorsmithing (Heavy armor). Brass and Silver do both: listed under
        // Weaponsmithing, Armorsmithing on Heavy armor (TinkerEffects.SkillFor).
        { ACE.Entity.Enum.MaterialType.Iron, Skill.Weaponsmithing },
        { ACE.Entity.Enum.MaterialType.Copper, Skill.Weaponsmithing },
        { ACE.Entity.Enum.MaterialType.Brass, Skill.Weaponsmithing },
        { ACE.Entity.Enum.MaterialType.Silver, Skill.Weaponsmithing },
        { ACE.Entity.Enum.MaterialType.Pyreal, Skill.Weaponsmithing },
        { ACE.Entity.Enum.MaterialType.Steel, Skill.Armorsmithing },
        { ACE.Entity.Enum.MaterialType.Bronze, Skill.Armorsmithing },
        { ACE.Entity.Enum.MaterialType.Gold, Skill.Armorsmithing },
        // Gearcrafting: gems on Sigil Trinkets (TrinketTinkering), three tinkers and four imbues
        { ACE.Entity.Enum.MaterialType.Hematite, Skill.Gearcrafting },
        { ACE.Entity.Enum.MaterialType.TigerEye, Skill.Gearcrafting },
        { ACE.Entity.Enum.MaterialType.Bloodstone, Skill.Gearcrafting },
        { ACE.Entity.Enum.MaterialType.Sapphire, Skill.Gearcrafting },
        { ACE.Entity.Enum.MaterialType.Ruby, Skill.Gearcrafting },
        { ACE.Entity.Enum.MaterialType.Amber, Skill.Gearcrafting },
        { ACE.Entity.Enum.MaterialType.Diamond, Skill.Gearcrafting },
        // retail Stoneworking
        /*
        {ACE.Entity.Enum.MaterialType.Alabaster, "Stoneworking"},
        {ACE.Entity.Enum.MaterialType.Granite, "Stoneworking"},
        {ACE.Entity.Enum.MaterialType.Marble, "Stoneworking"},
        {ACE.Entity.Enum.MaterialType.Obsidian, "Stoneworking"},
        {ACE.Entity.Enum.MaterialType.Sandstone, "Stoneworking"},
        {ACE.Entity.Enum.MaterialType.Ceramic, "Stoneworking"},
        {ACE.Entity.Enum.MaterialType.Porcelain, "Stoneworking"},
        {ACE.Entity.Enum.MaterialType.Ivory, "Stoneworking"}, */

        // Woodworking
        { ACE.Entity.Enum.MaterialType.Ebony, Skill.Woodworking },
        { ACE.Entity.Enum.MaterialType.Mahogany, Skill.Woodworking },
        { ACE.Entity.Enum.MaterialType.Oak, Skill.Woodworking },
        { ACE.Entity.Enum.MaterialType.Pine, Skill.Woodworking },
        { ACE.Entity.Enum.MaterialType.Teak, Skill.Woodworking }
    };

    private static bool IsImbueSource(ACE.Entity.Enum.MaterialType? material) =>
        material.HasValue && ImbueSalvage.Contains(material.Value);

    private static bool IsWeaponOnlyImbueSource(ACE.Entity.Enum.MaterialType? material) =>
        material == ACE.Entity.Enum.MaterialType.Aquamarine ||
        material == ACE.Entity.Enum.MaterialType.BlackGarnet ||
        material == ACE.Entity.Enum.MaterialType.Emerald ||
        material == ACE.Entity.Enum.MaterialType.ImperialTopaz ||
        material == ACE.Entity.Enum.MaterialType.Jet ||
        material == ACE.Entity.Enum.MaterialType.RedGarnet ||
        material == ACE.Entity.Enum.MaterialType.WhiteSapphire;

    private static Skill GetOffensiveImbuingSkill(WorldObject target)
    {
        if (target.WeenieType == WeenieType.Caster)
        {
            return Skill.Spellcrafting;
        }
        if (target.WeenieType is WeenieType.MeleeWeapon or WeenieType.Missile)
        {
            return Skill.Weaponsmithing;
        }
        if (target.WeenieType == WeenieType.MissileLauncher)
        {
            return Skill.Woodworking;
        }
        if (target.ItemType == ItemType.Armor || target.ItemType == ItemType.Clothing)
        {
            return target.ArmorWeightClass switch
            {
                (int)ACE.Entity.Enum.ArmorWeightClass.Heavy => Skill.Armorsmithing,
                (int)ACE.Entity.Enum.ArmorWeightClass.Cloth => Skill.Weaving,
                _ => Skill.Leatherworking,
            };
        }
        return Skill.Jewelcrafting;
    }

    private static bool HasArmorDefenseImbue(WorldObject target)
    {
        const uint armorDefenseFlags = (uint)(
            ImbuedEffectType.ReducedPhysicalDamageTaken |
            ImbuedEffectType.ReducedMagicalDamageTaken  |
            ImbuedEffectType.ReducedCriticalHitChance   |
            ImbuedEffectType.ReducedCriticalDamageTaken);
        return ((uint)target.GetImbuedEffects() & armorDefenseFlags) != 0;
    }
}
