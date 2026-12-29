using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Managers;
using ACE.Server.Market;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.WorldObjects;

/// <summary>
/// What an item can be infused with, set by PropertyInt.InfusionKind on the material and then on the item.
/// </summary>
public enum InfusionKind
{
    /// <summary>
    /// Olthoi North, on armor: acid protection
    /// </summary>
    WorkerVenom = 1,

    /// <summary>
    /// Olthoi North, on weapons that deal acid damage: armor penetration
    /// </summary>
    SoldierVenom = 2,

    /// <summary>
    /// Olthoi North, on jewelry: less acid damage taken
    /// </summary>
    LancerVenom = 3,

    /// <summary>
    /// Olthoi North, on shirts and pants: maximum health
    /// </summary>
    NobleVenom = 4,

    /// <summary>
    /// Esper Mountains, on armor: cold protection
    /// </summary>
    FrigidShard = 5,

    /// <summary>
    /// Esper Mountains, on weapons: their damage becomes cold
    /// </summary>
    RimeCore = 6,

    /// <summary>
    /// Esper Mountains, on cloaks: less frigid damage taken
    /// </summary>
    WhiteFire = 7,
}

/// <summary>
/// The swarm venoms of Olthoi North and the infusions of the Esper Mountains. An item holds one, for good, apart from its
/// tinkers, its permanent modification and its hourly treatment. They need no skill and never fail. Better gear takes more.
/// The effects are read from the kind while the item is worn, except for Rime Core and White Fire, which change the item.
/// </summary>
public class Infusion : Stackable
{
    /// <summary>
    /// A new biota be created taking all of its values from weenie.
    /// </summary>
    public Infusion(Weenie weenie, ObjectGuid guid)
        : base(weenie, guid) { }

    /// <summary>
    /// Restore a WorldObject from the database.
    /// </summary>
    public Infusion(Biota biota)
        : base(biota) { }

    /// <summary>
    /// Worker Venom and Frigid Shard: what they add to a piece's protection against their damage type
    /// </summary>
    public const double ProtectionBonus = 0.2;

    /// <summary>
    /// The most protection they, the piece itself, its spells and its treatment can come to together
    /// </summary>
    public const double ProtectionCap = 1.2;

    public const float SoldierArmorPenetration = 0.05f;

    /// <summary>
    /// Lancer Venom: acid damage taken, less per worn piece
    /// </summary>
    public const double LancerAcidReductionPerPiece = 0.01;

    public const int NobleHealthPerPiece = 10;

    /// <summary>
    /// White Fire: added to the share of frigid damage the cloak keeps out
    /// </summary>
    public const double WhiteFireProtection = 0.1;

    private const EquipMask ShirtOrPants = EquipMask.ChestWear | EquipMask.UpperLegWear;

    private const ImbuedEffectType OtherElementsRending =
        ImbuedEffectType.SlashRending
        | ImbuedEffectType.PierceRending
        | ImbuedEffectType.BludgeonRending
        | ImbuedEffectType.AcidRending
        | ImbuedEffectType.ElectricRending
        | ImbuedEffectType.FireRending
        | ImbuedEffectType.NetherRending;

    public static InfusionKind? GetKind(WorldObject obj)
    {
        var kind = obj?.GetProperty(PropertyInt.InfusionKind);

        return kind != null && Enum.IsDefined((InfusionKind)kind.Value) ? (InfusionKind)kind.Value : null;
    }

    public static string GetName(InfusionKind kind) =>
        kind switch
        {
            InfusionKind.WorkerVenom => "Worker Venom",
            InfusionKind.SoldierVenom => "Soldier Venom",
            InfusionKind.LancerVenom => "Lancer Venom",
            InfusionKind.NobleVenom => "Noble Venom",
            InfusionKind.FrigidShard => "Frigid Shard",
            InfusionKind.WhiteFire => "White Fire",
            _ => "Rime Core",
        };

    public static string GetEffectText(InfusionKind kind) =>
        kind switch
        {
            InfusionKind.WorkerVenom => $"+{ProtectionBonus} acid protection, up to {ProtectionCap}",
            InfusionKind.SoldierVenom => $"{Math.Round(SoldierArmorPenetration * 100)}% armor penetration",
            InfusionKind.LancerVenom => $"{Math.Round(LancerAcidReductionPerPiece * 100)}% less acid damage taken",
            InfusionKind.NobleVenom => $"+{NobleHealthPerPiece} maximum health",
            InfusionKind.FrigidShard => $"+{ProtectionBonus} cold protection, up to {ProtectionCap}",
            InfusionKind.WhiteFire => $"{Math.Round(WhiteFireProtection * 100)}% more frigid resistance",
            _ => "Its damage is cold",
        };

    /// <summary>
    /// How many an item of this tier takes: 1 up to tier 5, 2 at tier 6 and 3 at tier 7
    /// </summary>
    public static int GetCost(int tier) => Math.Clamp(tier - 4, 1, 3);

    public static int GetCost(WorldObject target) => GetCost(MarketBroker.GetItemTier(target, out _) ?? target.Tier ?? 0);

    /// <summary>
    /// Why this can't be infused, or null if it can
    /// </summary>
    public static string GetTargetError(InfusionKind kind, WorldObject target)
    {
        var name = GetName(kind);

        switch (kind)
        {
            case InfusionKind.WorkerVenom:
            case InfusionKind.FrigidShard:
                if (!ArmorTreatment.IsTreatable(target))
                {
                    return $"{name} can only be used on armor.";
                }

                var protection = kind == InfusionKind.WorkerVenom ? target.ArmorModVsAcid : target.ArmorModVsCold;

                if ((protection ?? 1.0) >= ProtectionCap)
                {
                    return $"The {target.NameWithMaterial} is already as well protected as {name} could make it.";
                }

                break;

            case InfusionKind.LancerVenom:
                if (target.ItemType != ItemType.Jewelry || target is SigilTrinket)
                {
                    return $"{name} can only be used on jewelry.";
                }

                break;

            case InfusionKind.NobleVenom:
                if (
                    target.ItemType != ItemType.Clothing
                    || (target.ArmorLevel ?? 0) > 0
                    || ((target.ValidLocations ?? 0) & ShirtOrPants) == 0
                )
                {
                    return $"{name} can only be used on shirts and pants.";
                }

                break;

            case InfusionKind.WhiteFire:
                if (((target.ValidLocations ?? 0) & EquipMask.Cloak) == 0)
                {
                    return $"{name} can only be used on cloaks.";
                }

                break;

            case InfusionKind.SoldierVenom:
                if (!IsWeapon(target) || target.W_DamageType != DamageType.Acid)
                {
                    return $"{name} can only be used on weapons that deal acid damage.";
                }

                break;

            case InfusionKind.RimeCore:
                if (!IsWeapon(target) || target.W_DamageType == DamageType.Undef)
                {
                    return $"{name} can only be used on weapons.";
                }

                if (target.W_DamageType == DamageType.Cold)
                {
                    return $"The {target.NameWithMaterial} already deals cold damage.";
                }

                if (target.GetProperty(PropertyBool.TrophyGear) ?? false)
                {
                    return $"The {target.NameWithMaterial} is what it is because of what it was made from. {name} can't change it.";
                }

                if (((ImbuedEffectType)(target.GetProperty(PropertyInt.ImbuedEffect) ?? 0) & OtherElementsRending) != 0)
                {
                    return $"The {target.NameWithMaterial} is imbued for the damage it deals now. {name} would waste it.";
                }

                break;
        }

        if (Destabilizer.IsQuestItem(target))
        {
            return $"{name} can't be used on quest items.";
        }

        var held = GetKind(target);

        return held != null ? $"The {target.NameWithMaterial} already holds {GetName(held.Value)}. That can't be undone." : null;
    }

    private static bool IsWeapon(WorldObject target) =>
        target.ItemType is ItemType.MeleeWeapon or ItemType.MissileWeapon or ItemType.Caster
        && ((target.ValidLocations ?? 0) & EquipMask.MissileAmmo) == 0
        && (target.MaxStackSize ?? 1) <= 1;

    /// <summary>
    /// What an infusion adds to a piece's protection against a damage type
    /// </summary>
    /// <param name="protection">The protection without it: the piece's own, its spells and its treatment</param>
    public static double GetProtectionBonus(WorldObject armor, DamageType damageType, double protection)
    {
        if (damageType is not (DamageType.Acid or DamageType.Cold))
        {
            return 0;
        }

        var kind = damageType == DamageType.Acid ? InfusionKind.WorkerVenom : InfusionKind.FrigidShard;

        return GetKind(armor) == kind ? Math.Clamp(ProtectionCap - protection, 0, ProtectionBonus) : 0;
    }

    public static float GetArmorPenetration(WorldObject weapon) =>
        GetKind(weapon) == InfusionKind.SoldierVenom ? SoldierArmorPenetration : 0.0f;

    /// <summary>
    /// The acid damage a creature takes, with the Lancer Venom it wears
    /// </summary>
    public static double GetAcidDamageMod(Creature wearer) =>
        1.0 - LancerAcidReductionPerPiece * CountWorn(wearer, InfusionKind.LancerVenom);

    public static int GetMaxHealth(Creature wearer) => NobleHealthPerPiece * CountWorn(wearer, InfusionKind.NobleVenom);

    /// <summary>
    /// Whether putting the item on or taking it off changes the wearer's maximum health, which the client then has to be told
    /// </summary>
    public static bool ChangesMaxHealth(WorldObject item) => GetKind(item) == InfusionKind.NobleVenom;

    public static int CountWorn(Creature wearer, InfusionKind kind) =>
        wearer is Player player
            ? player.EquippedObjects.Values.Count(item => item.GetProperty(PropertyInt.InfusionKind) == (int)kind)
            : 0;

    public static void Apply(WorldObject target, InfusionKind kind)
    {
        target.SetProperty(PropertyInt.InfusionKind, (int)kind);

        if (kind == InfusionKind.RimeCore)
        {
            target.W_DamageType = DamageType.Cold;
            target.UiEffects = ACE.Entity.Enum.UiEffects.Frost;
        }
        else if (kind == InfusionKind.WhiteFire)
        {
            target.GearFrigidProtectionMod = (target.GearFrigidProtectionMod ?? 0) + WhiteFireProtection;
        }
    }

    /// <summary>
    /// The infusion's entry in the appraisal's Additional Properties list and its Property Descriptions line, or null
    /// </summary>
    public static (string Name, string Description)? GetAppraisalProperty(WorldObject item)
    {
        var kind = item is Infusion ? null : GetKind(item);

        return kind == null ? null : (GetName(kind.Value), $"~ {GetName(kind.Value)}: {GetEffectText(kind.Value)}.\n");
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

        if (
            kind == null
            || target == player
            || player.FindObject(source.Guid.Full, Player.SearchLocations.MyInventory) == null
            || !RecipeManager.VerifyUse(player, source, target)
        )
        {
            player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
            return;
        }

        var error = GetError(player, source, target, kind.Value, out var cost);

        if (error != null)
        {
            SendCraftMessage(player, error);
            return;
        }

        if (!confirmed)
        {
            var used = cost == 1 ? $"1 {source.Name}" : $"{cost} {source.PluralName ?? source.Name + "s"}";
            var question =
                $"Infuse the {target.NameWithMaterial} for good, using {used}? {GetEffectText(kind.Value)}. It can't be undone or replaced.";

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
                // either could have been dropped, traded or worn during the motion
                if (
                    player.FindObject(source.Guid.Full, Player.SearchLocations.MyInventory) == null
                    || !RecipeManager.VerifyUse(player, source, target)
                )
                {
                    return;
                }

                var lateError = GetError(player, source, target, kind.Value, out var lateCost);

                if (lateError != null)
                {
                    player.Session.Network.EnqueueSend(new GameMessageSystemChat(lateError, ChatMessageType.Craft));
                    return;
                }

                if (!player.TryConsumeFromInventoryWithNetworking(source, lateCost))
                {
                    return;
                }

                Apply(target, kind.Value);
                target.SaveBiotaToDatabase();
                player.EnqueueBroadcast(new GameMessageUpdateObject(target));

                player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"You infuse the {target.NameWithMaterial} with {GetName(kind.Value)}. {GetEffectText(kind.Value)}.",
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

    private static string GetError(Player player, WorldObject source, WorldObject target, InfusionKind kind, out int cost)
    {
        cost = 0;

        var error = GetTargetError(kind, target);

        if (error != null)
        {
            return error;
        }

        // the client learns a new maximum health or weapon damage type when the item is put on, and the server a new resistance
        if (kind is InfusionKind.NobleVenom or InfusionKind.RimeCore or InfusionKind.WhiteFire && player.EquippedObjects.ContainsKey(target.Guid))
        {
            return $"Take the {target.NameWithMaterial} off before you infuse it.";
        }

        // too rare to ask for more than one
        cost = kind == InfusionKind.WhiteFire ? 1 : GetCost(target);

        return (source.StackSize ?? 1) < cost
            ? $"The {target.NameWithMaterial} takes {cost} {source.PluralName ?? source.Name + "s"}, in one stack."
            : null;
    }
}
