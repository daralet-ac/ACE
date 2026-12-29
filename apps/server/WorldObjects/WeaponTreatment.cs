using System;
using ACE.Common;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Factories;
using ACE.Server.Managers;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.WorldObjects;

/// <summary>
/// The weapon crafts, set by PropertyInt.WeaponTreatmentKind on the craft item.
/// </summary>
public enum WeaponTreatmentKind
{
    /// <summary>
    /// Treatment (Weaponsmithing): slashing and piercing melee and thrown weapons
    /// </summary>
    SharpeningStone = 1,

    /// <summary>
    /// Treatment (Weaponsmithing): bludgeoning melee and thrown weapons
    /// </summary>
    WeightStone = 2,

    /// <summary>
    /// Treatment (Spellcrafting): casters, and weapons with a proc spell
    /// </summary>
    ArcaneOil = 3,

    /// <summary>
    /// Modification (Woodworking): melee, thrown and missile weapons attack faster
    /// </summary>
    BalancedGrip = 4,

    /// <summary>
    /// Modification (Woodworking): melee, thrown and missile weapons attack slower but hit harder
    /// </summary>
    WeightedGrip = 5,

    /// <summary>
    /// Modification (Woodworking): spells cast with a caster cost less mana
    /// </summary>
    Lacquer = 6,

    /// <summary>
    /// Treatment (Weaponsmithing unique): slashing and piercing melee and thrown weapons sometimes make the target bleed
    /// </summary>
    SerratedEdge = 7,

    /// <summary>
    /// Treatment (Weaponsmithing unique): melee and thrown weapons gain armor penetration
    /// </summary>
    RendingStone = 8,

    /// <summary>
    /// Treatment (Weaponsmithing unique): attunes to the first creature type it damages, then deals more damage to it
    /// </summary>
    SlayersEdge = 9,

    /// <summary>
    /// Modification (Weaponsmithing unique): melee and thrown weapons land more critical hits
    /// </summary>
    HonedEdge = 10,

    /// <summary>
    /// Treatment (Spellcrafting unique): part of a war spell's damage splashes onto nearby monsters
    /// </summary>
    VolatileOil = 11,

    /// <summary>
    /// Treatment (Spellcrafting unique): part of the spell damage dealt comes back as mana
    /// </summary>
    SiphonOil = 12,

    /// <summary>
    /// Modification (Woodworking unique): missile launchers hit harder, a little slower
    /// </summary>
    CompositeLimbs = 13,

    /// <summary>
    /// Modification (Spellcrafting unique): weapons with a proc spell proc more often
    /// </summary>
    SpellEtching = 14,

    /// <summary>
    /// Modification (Spellcrafting unique): casters land more critical spells
    /// </summary>
    FocusingLens = 15,

    /// <summary>
    /// Ammunition (Woodworking unique): the stack's next arrows, quarrels or darts sometimes make the target bleed
    /// </summary>
    BarbedArrowheads = 16,

    /// <summary>
    /// Ammunition (Woodworking unique): the stack's next arrows, quarrels or darts are more accurate
    /// </summary>
    FlightFeathers = 17,

    /// <summary>
    /// Modification (Jewelcrafting unique): one more jewel socket than the item's kind allows. It takes the item's one
    /// permanent modification (or armor modification). Replacing it takes the socket off again (RemoveTwinSetting)
    /// </summary>
    TwinSetting = 18,
}

/// <summary>
/// Weapon crafts. A weapon has two slots, and each holds one craft at a time:
/// - Treatment, for an hour: a Sharpening or Weight Stone (more physical damage), or Arcane Oil (more spell damage).
///   Using another treatment while one lasts asks first, then replaces it; using the same one starts its hour again.
/// - Modification, permanent: a Balanced Grip (faster attacks), a Weighted Grip (slower attacks that hit harder),
///   or Lacquer on a caster (cheaper spells). Fitting a different one asks first, then replaces it. A Twin Setting
///   takes this slot too (on armor, the armor modification).
/// </summary>
public class WeaponTreatment : Stackable
{
    /// <summary>
    /// A new biota be created taking all of its values from weenie.
    /// </summary>
    public WeaponTreatment(Weenie weenie, ObjectGuid guid)
        : base(weenie, guid)
    {
        SetEphemeralValues();
    }

    /// <summary>
    /// Restore a WorldObject from the database.
    /// </summary>
    public WeaponTreatment(Biota biota)
        : base(biota)
    {
        SetEphemeralValues();
    }

    private void SetEphemeralValues() { }

    /// <summary>
    /// How long a treatment lasts, in seconds
    /// </summary>
    public const double DurationSeconds = 3600;

    /// <summary>
    /// The damage multiplier while a treatment lasts
    /// </summary>
    public const float TreatmentDamageMod = 1.05f;

    /// <summary>
    /// Balanced Grip: attack speed multiplier
    /// </summary>
    public const float BalancedGripSpeedMod = 1.05f;

    /// <summary>
    /// Weighted Grip: attack speed multiplier
    /// </summary>
    public const float WeightedGripSpeedMod = 0.90f;

    /// <summary>
    /// Weighted Grip: damage multiplier. With the slower attacks this is about the same damage over time as a Balanced Grip
    /// (1.17 / (1 / 0.90) = 1.053), in fewer, bigger hits.
    /// </summary>
    public const float WeightedGripDamageMod = 1.17f;

    /// <summary>
    /// Lacquer: mana cost multiplier for spells cast with the caster
    /// </summary>
    public const float LacquerManaCostMod = 0.95f;

    /// <summary>
    /// Serrated Edge and Barbed Arrowheads: the chance per hit to make the target bleed, and the share of the hit it bleeds
    /// for in all, over the bleed's 4 ticks
    /// </summary>
    public const double CraftBleedChance = 0.10;

    public const float CraftBleedShare = 1.0f;

    /// <summary>
    /// Rending Stone: armor penetration, added to the weapon's other penetration (see ArmorPenetration)
    /// </summary>
    public const float RendingArmorPenetration = 0.10f;

    /// <summary>
    /// Slayer's Edge: damage multiplier against the attuned creature type
    /// </summary>
    public const float SlayerDamageMod = 1.15f;

    /// <summary>
    /// Honed Edge: added critical chance
    /// </summary>
    public const float HonedCritChance = 0.05f;

    /// <summary>
    /// Volatile Oil: share of a war spell's damage that splashes, and how far
    /// </summary>
    public const float VolatileSplashShare = 0.20f;

    public const float VolatileSplashRadius = 3.0f;

    /// <summary>
    /// Siphon Oil: share of spell damage dealt that comes back as mana
    /// </summary>
    public const float SiphonManaShare = 0.03f;

    /// <summary>
    /// Composite Limbs: launcher damage and attack speed multipliers
    /// </summary>
    public const float CompositeDamageMod = 1.12f;

    public const float CompositeSpeedMod = 0.95f;

    /// <summary>
    /// Spell Etching: proc chance multiplier
    /// </summary>
    public const float EtchingProcChanceMod = 1.25f;

    /// <summary>
    /// Focusing Lens: added spell critical chance
    /// </summary>
    public const float FocusingLensCritChance = 0.05f;

    /// <summary>
    /// Flight Feathers: missile attack skill multiplier
    /// </summary>
    public const float FlightFeathersAttackMod = 1.05f;

    public static WeaponTreatmentKind? GetKind(WorldObject treatment)
    {
        var kind = treatment.GetProperty(PropertyInt.WeaponTreatmentKind);

        return kind is >= (int)WeaponTreatmentKind.SharpeningStone and <= (int)WeaponTreatmentKind.TwinSetting
            ? (WeaponTreatmentKind)kind.Value
            : null;
    }

    /// <summary>
    /// Gemcutter's Loupe (Jewelcrafting): carrying one gives more salvage from gems
    /// </summary>
    public const uint GemcuttersLoupeWcid = 1068161;

    /// <summary>
    /// The found recipe that teaches Resonant Cut. Knowing it is the whole effect: there's no item.
    /// </summary>
    public const uint ResonantCutRecipeWcid = 1052801;

    /// <summary>
    /// Gemcutter's Loupe: extra salvage from gems while it's carried
    /// </summary>
    public const double LoupeGemSalvageBonus = 0.25;

    /// <summary>
    /// Resonant Cut: the most quality a botched carve can lose
    /// </summary>
    public const int ResonantCutMaxQualityLoss = 1;

    /// <summary>
    /// True for the crafts that go on a stack of ammunition
    /// </summary>
    public static bool IsAmmoCraft(WeaponTreatmentKind kind)
    {
        return kind is WeaponTreatmentKind.BarbedArrowheads or WeaponTreatmentKind.FlightFeathers;
    }

    /// <summary>
    /// True for the hourly treatments that use the oil timer: spell crafts
    /// </summary>
    public static bool IsOil(WeaponTreatmentKind kind)
    {
        return kind is WeaponTreatmentKind.ArcaneOil or WeaponTreatmentKind.VolatileOil or WeaponTreatmentKind.SiphonOil;
    }

    /// <summary>
    /// True for the permanent crafts that replace each other (Grips, Lacquer), false for the hourly treatments (stones, Arcane Oil)
    /// </summary>
    public static bool IsModification(WeaponTreatmentKind kind)
    {
        return kind
            is WeaponTreatmentKind.BalancedGrip
                or WeaponTreatmentKind.WeightedGrip
                or WeaponTreatmentKind.Lacquer
                or WeaponTreatmentKind.HonedEdge
                or WeaponTreatmentKind.CompositeLimbs
                or WeaponTreatmentKind.SpellEtching
                or WeaponTreatmentKind.FocusingLens;
    }

    /// <summary>
    /// The expiration property of an hourly treatment. Both stones share one.
    /// </summary>
    public static PropertyFloat GetExpirationProperty(WeaponTreatmentKind kind)
    {
        return IsOil(kind) ? PropertyFloat.ArcaneOilExpiration : PropertyFloat.WeaponStoneExpiration;
    }

    private static bool IsWeapon(WorldObject target)
    {
        return target.WeenieType is WeenieType.MeleeWeapon or WeenieType.MissileLauncher or WeenieType.Missile;
    }

    /// <summary>
    /// Melee weapons and thrown weapons: the ones that take stones
    /// </summary>
    private static bool TakesStones(WorldObject target)
    {
        return target.WeenieType is WeenieType.MeleeWeapon or WeenieType.Missile;
    }

    /// <summary>
    /// Why the craft can't go on this item, or null if it can
    /// </summary>
    public static string GetTargetError(WeaponTreatmentKind kind, WorldObject target)
    {
        var error = GetKindError(kind, target);

        if (error != null)
        {
            return error;
        }

        // the hourly treatments and the ammunition crafts wear off, so quest items can have those
        if ((IsModification(kind) || kind == WeaponTreatmentKind.TwinSetting) && Destabilizer.IsQuestItem(target))
        {
            return $"{GetName(kind)} can't be used on quest items.";
        }

        return IsModification(kind) ? GetTwinSettingRemovalError(target) : null;
    }

    private const DamageType Edged = DamageType.Slash | DamageType.Pierce;

    private const DamageType Physical = Edged | DamageType.Bludgeon;

    /// <summary>
    /// The physical damage types a stone goes by. An elemental weapon has none of its own, so it goes by what the weapon is:
    /// a flaming mace takes a weight stone. Unarmed and thrown weapons come both ways, so elemental ones take either stone.
    /// </summary>
    public static DamageType GetStoneDamageTypes(WorldObject weapon)
    {
        if (weapon.W_DamageType == DamageType.Undef)
        {
            return DamageType.Undef;
        }

        var physical = weapon.W_DamageType & Physical;

        if (physical != 0)
        {
            return physical;
        }

        return weapon.WeaponSkill switch
        {
            Skill.Axe or Skill.Sword or Skill.Spear or Skill.Dagger => Edged,
            Skill.Mace or Skill.Staff => DamageType.Bludgeon,
            _ => Physical,
        };
    }

    private static string GetKindError(WeaponTreatmentKind kind, WorldObject target)
    {
        switch (kind)
        {
            case WeaponTreatmentKind.SharpeningStone:
                if (!TakesStones(target))
                {
                    return "A sharpening stone can only be used on a melee or thrown weapon.";
                }

                if ((GetStoneDamageTypes(target) & Edged) == 0)
                {
                    return "A sharpening stone can only hone a slashing or piercing weapon. Try a weight stone.";
                }

                return null;

            case WeaponTreatmentKind.WeightStone:
                if (!TakesStones(target))
                {
                    return "A weight stone can only be used on a melee or thrown weapon.";
                }

                if ((GetStoneDamageTypes(target) & DamageType.Bludgeon) == 0)
                {
                    return "A weight stone can only balance a bludgeoning weapon. Try a sharpening stone.";
                }

                return null;

            case WeaponTreatmentKind.ArcaneOil:
                if (target.WeenieType == WeenieType.Caster)
                {
                    return null;
                }

                if (IsWeapon(target) && target.ProcSpell.HasValue)
                {
                    return null;
                }

                return "Arcane Oil can only be used on a caster, or on a weapon with a spell that triggers on hit.";

            case WeaponTreatmentKind.BalancedGrip:
            case WeaponTreatmentKind.WeightedGrip:
                return IsWeapon(target) ? null : "A grip can only be fitted to a melee, thrown or missile weapon.";

            case WeaponTreatmentKind.Lacquer:
                return target.WeenieType == WeenieType.Caster ? null : "Lacquer can only be used on a caster.";

            case WeaponTreatmentKind.SerratedEdge:
                if (!TakesStones(target) || (target.W_DamageType & (DamageType.Slash | DamageType.Pierce)) == 0)
                {
                    return "A Serrated Edge can only be put on a slashing or piercing melee or thrown weapon.";
                }

                return null;

            case WeaponTreatmentKind.RendingStone:
            case WeaponTreatmentKind.HonedEdge:
                return TakesStones(target) ? null : $"A {GetName(kind)} can only be used on a melee or thrown weapon.";

            case WeaponTreatmentKind.SlayersEdge:
                return IsWeapon(target) ? null : "A Slayer's Edge can only be used on a melee, thrown or missile weapon.";

            case WeaponTreatmentKind.VolatileOil:
            case WeaponTreatmentKind.SiphonOil:
                if (target.WeenieType == WeenieType.Caster || (IsWeapon(target) && target.ProcSpell.HasValue))
                {
                    return null;
                }

                return $"{GetName(kind)} can only be used on a caster, or on a weapon with a spell that triggers on hit.";

            case WeaponTreatmentKind.CompositeLimbs:
                return target.WeenieType == WeenieType.MissileLauncher ? null : "Composite Limbs can only be fitted to a bow, crossbow or atlatl.";

            case WeaponTreatmentKind.SpellEtching:
                if ((IsWeapon(target) || target.WeenieType == WeenieType.Caster) && target.ProcSpell.HasValue)
                {
                    return null;
                }

                return "Spell Etching can only be used on a weapon with a spell that triggers on hit.";

            case WeaponTreatmentKind.FocusingLens:
                return target.WeenieType == WeenieType.Caster ? null : "A Focusing Lens can only be fitted to a caster.";

            case WeaponTreatmentKind.BarbedArrowheads:
            case WeaponTreatmentKind.FlightFeathers:
                return target.WeenieType == WeenieType.Ammunition ? null : $"{GetName(kind)} can only be used on arrows, quarrels or darts.";

            case WeaponTreatmentKind.TwinSetting:
                if (!(IsWeapon(target) && target.WeenieType != WeenieType.Missile) && target.WeenieType != WeenieType.Caster
                    && (target.ArmorLevel ?? 0) <= 0 && target.ItemType != ItemType.Jewelry)
                {
                    return "A Twin Setting can only be fitted to armor, a weapon, a caster or jewelry.";
                }

                if (target.GetProperty(PropertyBool.TwinSetting) == true)
                {
                    return $"The {target.NameWithMaterial} already has a Twin Setting.";
                }

                // it replaces the armor modification, which changes the armor's stats
                return target.ArmorCraftApplied == true && target.CurrentWieldedLocation != null
                    ? $"You must take off the {target.NameWithMaterial} first."
                    : null;
        }

        return "That can't be treated.";
    }

    /// <summary>
    /// The jewel sockets the item keeps without its Twin Setting
    /// </summary>
    private static int GetSocketsWithoutTwinSetting(WorldObject target)
    {
        var sockets = target.JewelSockets ?? 0;
        var limit = LootGenerationFactory.ItemSocketLimit(target) - 1;

        return sockets > limit ? sockets - 1 : sockets;
    }

    /// <summary>
    /// Why the item's Twin Setting can't be replaced, or null if it can or there is none: its jewels have to fit in the
    /// sockets that are left, so no jewel is lost
    /// </summary>
    public static string GetTwinSettingRemovalError(WorldObject target)
    {
        if (target.GetProperty(PropertyBool.TwinSetting) != true)
        {
            return null;
        }

        var socketsLeft = GetSocketsWithoutTwinSetting(target);
        var jewels = 0;

        for (var i = 0; i < (target.JewelSockets ?? 0); i++)
        {
            var legacyJewel = i switch
            {
                0 => target.JewelSocket1,
                1 => target.JewelSocket2,
                _ => null,
            };
            var hasLegacyJewel = legacyJewel != null && !legacyJewel.StartsWith("Empty");

            if (hasLegacyJewel || target.GetProperty(Jewel.SocketedJewelDetails[i].JewelSocketMaterialIntId) != null)
            {
                jewels++;
            }

            // a jewel from before the socket properties can't be moved to another socket
            if (hasLegacyJewel && i >= socketsLeft)
            {
                jewels = int.MaxValue;
                break;
            }
        }

        return jewels > socketsLeft
            ? $"Replacing the Twin Setting removes a jewel socket from the {target.NameWithMaterial}, and they all hold jewels. Remove the jewels first."
            : null;
    }

    /// <summary>
    /// Takes the Twin Setting and its socket off. A jewel in the last socket moves to an empty one.
    /// </summary>
    public static void RemoveTwinSetting(WorldObject target)
    {
        if (target.GetProperty(PropertyBool.TwinSetting) != true)
        {
            return;
        }

        var sockets = target.JewelSockets ?? 0;
        var socketsLeft = GetSocketsWithoutTwinSetting(target);

        if (socketsLeft < sockets)
        {
            var last = Jewel.SocketedJewelDetails[socketsLeft];
            var material = target.GetProperty(last.JewelSocketMaterialIntId);

            if (material != null)
            {
                for (var i = 0; i < socketsLeft; i++)
                {
                    var socket = Jewel.SocketedJewelDetails[i];
                    var legacyJewel = i switch
                    {
                        0 => target.JewelSocket1,
                        1 => target.JewelSocket2,
                        _ => null,
                    };

                    if (
                        target.GetProperty(socket.JewelSocketMaterialIntId) != null
                        || (legacyJewel != null && !legacyJewel.StartsWith("Empty"))
                    )
                    {
                        continue;
                    }

                    target.SetProperty(socket.JewelSocketMaterialIntId, material.Value);

                    if (target.GetProperty(last.JewelSocketQualityIntId) is { } quality)
                    {
                        target.SetProperty(socket.JewelSocketQualityIntId, quality);
                    }

                    if (target.GetProperty(last.JewelSocketAlternateEffect) is { } alternate)
                    {
                        target.SetProperty(socket.JewelSocketAlternateEffect, alternate);
                    }

                    target.RemoveProperty(last.JewelSocketMaterialIntId);
                    target.RemoveProperty(last.JewelSocketQualityIntId);
                    target.RemoveProperty(last.JewelSocketAlternateEffect);
                    break;
                }
            }

            target.JewelSockets = socketsLeft;
        }

        target.RemoveProperty(PropertyBool.TwinSetting);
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

    /// <summary>
    /// The permanent modification on this weapon, if any
    /// </summary>
    public static WeaponTreatmentKind? GetModification(WorldObject weapon)
    {
        var kind = weapon?.GetProperty(PropertyInt.WeaponModificationKind);

        return kind is >= (int)WeaponTreatmentKind.SharpeningStone and <= (int)WeaponTreatmentKind.FlightFeathers
            && IsModification((WeaponTreatmentKind)kind.Value)
            ? (WeaponTreatmentKind)kind.Value
            : null;
    }

    /// <summary>
    /// The hourly treatment still on this weapon, if any, and how long it has left
    /// </summary>
    public static (WeaponTreatmentKind? Kind, double SecondsLeft) GetActiveTreatment(WorldObject weapon, double? now = null)
    {
        var time = now ?? Time.GetUnixTime();

        if (weapon == null)
        {
            return (null, 0);
        }

        // treatments put on since 2026-12-18 record their kind
        var recorded = weapon.GetProperty(PropertyInt.WeaponTreatmentActiveKind);

        if (recorded is >= (int)WeaponTreatmentKind.SharpeningStone and <= (int)WeaponTreatmentKind.FlightFeathers)
        {
            var recordedKind = (WeaponTreatmentKind)recorded.Value;

            if (!IsModification(recordedKind) && !IsAmmoCraft(recordedKind))
            {
                var left = GetSecondsRemaining(weapon, recordedKind, time);

                return left > 0 ? (recordedKind, left) : (null, 0);
            }
        }

        var stone = GetSecondsRemaining(weapon, WeaponTreatmentKind.SharpeningStone, time);

        if (stone > 0)
        {
            var kind = (weapon.W_DamageType & (DamageType.Slash | DamageType.Pierce)) != 0
                ? WeaponTreatmentKind.SharpeningStone
                : WeaponTreatmentKind.WeightStone;

            return (kind, stone);
        }

        var oil = GetSecondsRemaining(weapon, WeaponTreatmentKind.ArcaneOil, time);

        if (oil > 0)
        {
            return (WeaponTreatmentKind.ArcaneOil, oil);
        }

        return (null, 0);
    }

    /// <summary>
    /// The question to ask before using this craft, or null if nothing would be replaced
    /// </summary>
    public static string GetConfirmQuestion(WeaponTreatmentKind kind, WorldObject source, WorldObject target, double now)
    {
        if (IsAmmoCraft(kind))
        {
            if (target is Ammunition { AmmoEffectUsesRemaining: > 0 } ammo)
            {
                var current = (AmmoEffect)(ammo.AmmoEffect ?? 0);

                return $"The {target.Name} are already {DescribeAmmoEffect(current)} for {ammo.AmmoEffectUsesRemaining} more shots. The {source.Name} replace that.";
            }

            return null;
        }

        if (IsModification(kind) || kind == WeaponTreatmentKind.TwinSetting)
        {
            if (target.GetProperty(PropertyBool.TwinSetting) == true || target.ArmorCraftApplied == true)
            {
                return ArmorPatch.GetReplaceWarning(target, source.Name);
            }

            var current = GetModification(target);

            if (current == null)
            {
                return null;
            }

            return $"WARNING: The {target.NameWithMaterial} has a {GetName(current.Value)}. The {source.Name} replaces it, and the {GetName(current.Value)} is lost.";
        }

        var (active, secondsLeft) = GetActiveTreatment(target, now);

        if (active == null)
        {
            return null;
        }

        // both stones count as the same treatment, so a sharpening stone refreshes a sharpening stone
        var bothStones = active.Value is WeaponTreatmentKind.SharpeningStone or WeaponTreatmentKind.WeightStone
            && kind is WeaponTreatmentKind.SharpeningStone or WeaponTreatmentKind.WeightStone;

        if (active.Value == kind || bothStones)
        {
            return $"The {target.NameWithMaterial} is still treated for {FormatTime(secondsLeft)}. Using the {source.Name} starts its hour again.";
        }

        return $"The {target.NameWithMaterial} has {GetName(active.Value)} for {FormatTime(secondsLeft)} more. The {source.Name} replaces it.";
    }

    public static void UseObjectOnTarget(Player player, WorldObject source, WorldObject target, bool confirmed = false)
    {
        if (player.IsBusy)
        {
            player.SendUseDoneEvent(WeenieError.YoureTooBusy);
            return;
        }

        // a wielded weapon can be treated too: its damage, speed and spell cost are read from it on every use
        if (!RecipeManager.VerifyUse(player, source, target))
        {
            player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
            return;
        }

        var kind = GetKind(source);

        if (kind == null)
        {
            player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
            return;
        }

        var targetError = GetTargetError(kind.Value, target);

        if (targetError != null)
        {
            SendCraftMessage(player, targetError);
            return;
        }

        if (IsModification(kind.Value) && GetModification(target) == kind.Value)
        {
            SendCraftMessage(player, $"The {target.NameWithMaterial} already has a {GetName(kind.Value)}.");
            return;
        }

        var maxWieldReq = ArmorPatch.GetMaxWieldReq(source);

        if (maxWieldReq.HasValue && !ArmorPatch.CanPatch(ArmorPatch.GetTargetWieldReq(target), maxWieldReq.Value))
        {
            SendCraftMessage(
                player,
                $"The {target.NameWithMaterial} is too fine for a {source.Name}. It can only be used on weapons with a wield requirement of {maxWieldReq.Value} or less."
            );
            return;
        }

        var question = GetConfirmQuestion(kind.Value, source, target, Time.GetUnixTime());

        if (!confirmed && question != null)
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
                Apply(target, kind.Value, Time.GetUnixTime());

                player.EnqueueBroadcast(new GameMessageUpdateObject(target));
                player.TryConsumeFromInventoryWithNetworking(source, 1);

                var duration = IsModification(kind.Value) || kind == WeaponTreatmentKind.TwinSetting
                    ? " from now on"
                    : IsAmmoCraft(kind.Value) ? "" : " for the next hour";

                player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"You apply the {source.Name} to the {target.NameWithMaterial}. {GetEffectText(kind.Value)}{duration}.",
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

    /// <summary>
    /// Puts the craft in its slot, replacing whatever was there
    /// </summary>
    public static void Apply(WorldObject target, WeaponTreatmentKind kind, double now)
    {
        if (kind == WeaponTreatmentKind.TwinSetting)
        {
            ArmorPatch.Remove(target);
            target.SetProperty(PropertyBool.TwinSetting, true);
            target.RemoveProperty(PropertyInt.WeaponModificationKind);
            return;
        }

        if (IsAmmoCraft(kind))
        {
            var effect = kind == WeaponTreatmentKind.BarbedArrowheads ? AmmoEffect.Barbed : AmmoEffect.Fletched;
            var uses = target.AmmoType is ACE.Entity.Enum.AmmoType.Arrow ? 1000 : 500;

            target.SetProperty(PropertyInt.AmmoEffect, (int)effect);
            target.SetProperty(PropertyInt.AmmoEffectUsesRemaining, uses);
            return;
        }

        if (IsModification(kind))
        {
            RemoveTwinSetting(target);
            target.SetProperty(PropertyInt.WeaponModificationKind, (int)kind);
            return;
        }

        target.RemoveProperty(PropertyFloat.WeaponStoneExpiration);
        target.RemoveProperty(PropertyFloat.ArcaneOilExpiration);
        target.RemoveProperty(PropertyInt.CraftAttunedCreatureType);
        target.SetProperty(GetExpirationProperty(kind), now + DurationSeconds);
        target.SetProperty(PropertyInt.WeaponTreatmentActiveKind, (int)kind);
    }

    public static string DescribeAmmoEffect(AmmoEffect effect)
    {
        return effect switch
        {
            AmmoEffect.Barbed => "barbed",
            AmmoEffect.Fletched => "fletched with flight feathers",
            _ => "sharpened",
        };
    }

    public static string GetName(WeaponTreatmentKind kind)
    {
        return kind switch
        {
            WeaponTreatmentKind.SharpeningStone => "Sharpening Stone",
            WeaponTreatmentKind.WeightStone => "Weight Stone",
            WeaponTreatmentKind.ArcaneOil => "Arcane Oil",
            WeaponTreatmentKind.BalancedGrip => "Balanced Grip",
            WeaponTreatmentKind.WeightedGrip => "Weighted Grip",
            WeaponTreatmentKind.SerratedEdge => "Serrated Edge",
            WeaponTreatmentKind.RendingStone => "Rending Stone",
            WeaponTreatmentKind.SlayersEdge => "Slayer's Edge",
            WeaponTreatmentKind.HonedEdge => "Honed Edge",
            WeaponTreatmentKind.VolatileOil => "Volatile Oil",
            WeaponTreatmentKind.SiphonOil => "Siphon Oil",
            WeaponTreatmentKind.CompositeLimbs => "Composite Limbs",
            WeaponTreatmentKind.SpellEtching => "Spell Etching",
            WeaponTreatmentKind.FocusingLens => "Focusing Lens",
            WeaponTreatmentKind.BarbedArrowheads => "Barbed Arrowheads",
            WeaponTreatmentKind.FlightFeathers => "Flight Feathers",
            WeaponTreatmentKind.TwinSetting => "Twin Setting",
            _ => "Lacquer",
        };
    }

    private static string Percent(float mod)
    {
        return $"{Math.Round(Math.Abs(mod - 1) * 100)}%";
    }

    public static string GetEffectText(WeaponTreatmentKind kind)
    {
        return kind switch
        {
            WeaponTreatmentKind.ArcaneOil => $"Its spells deal {Percent(TreatmentDamageMod)} more damage",
            WeaponTreatmentKind.BalancedGrip => $"It attacks {Percent(BalancedGripSpeedMod)} faster",
            WeaponTreatmentKind.WeightedGrip =>
                $"It attacks {Percent(WeightedGripSpeedMod)} slower and deals {Percent(WeightedGripDamageMod)} more damage",
            WeaponTreatmentKind.Lacquer => $"Spells cast with it cost {Percent(LacquerManaCostMod)} less mana",
            WeaponTreatmentKind.SerratedEdge =>
                $"Its hits have a {Math.Round(CraftBleedChance * 100)}% chance to make the target bleed for {Math.Round(CraftBleedShare * 100)}% of the hit",
            WeaponTreatmentKind.RendingStone => $"It has +{Math.Round(RendingArmorPenetration * 100)}% armor penetration",
            WeaponTreatmentKind.SlayersEdge =>
                $"It attunes to the first creature type it damages, and deals {Percent(SlayerDamageMod)} more damage to that type",
            WeaponTreatmentKind.HonedEdge => $"It has +{Math.Round(HonedCritChance * 100)}% critical chance",
            WeaponTreatmentKind.VolatileOil =>
                $"{Math.Round(VolatileSplashShare * 100)}% of its war spell damage also hits monsters within {VolatileSplashRadius} m of the target",
            WeaponTreatmentKind.SiphonOil => $"{Math.Round(SiphonManaShare * 100)}% of its spell damage comes back to you as mana",
            WeaponTreatmentKind.CompositeLimbs =>
                $"It deals {Percent(CompositeDamageMod)} more damage and attacks {Percent(CompositeSpeedMod)} slower",
            WeaponTreatmentKind.SpellEtching => $"Its spell triggers {Percent(EtchingProcChanceMod)} more often",
            WeaponTreatmentKind.FocusingLens => $"Its spells have +{Math.Round(FocusingLensCritChance * 100)}% critical chance",
            WeaponTreatmentKind.BarbedArrowheads =>
                $"The next shots have a {Math.Round(CraftBleedChance * 100)}% chance to make the target bleed for {Math.Round(CraftBleedShare * 100)}% of the hit",
            WeaponTreatmentKind.FlightFeathers => $"The next shots have {Percent(FlightFeathersAttackMod)} more attack skill",
            WeaponTreatmentKind.TwinSetting => "It can hold one more jewel (fill the socket with a Bezel Fragment)",
            _ => $"It deals {Percent(TreatmentDamageMod)} more damage",
        };
    }

    public static double GetSecondsRemaining(WorldObject weapon, WeaponTreatmentKind kind, double? now = null)
    {
        var expiration = weapon?.GetProperty(GetExpirationProperty(kind));

        if (expiration == null)
        {
            return 0;
        }

        return Math.Max(0, expiration.Value - (now ?? Time.GetUnixTime()));
    }

    /// <summary>
    /// The physical damage multiplier from a stone and a Weighted Grip on the weapon
    /// </summary>
    public static float GetPhysicalDamageMod(WorldObject weapon)
    {
        if (weapon == null || !IsWeapon(weapon))
        {
            return 1.0f;
        }

        var mod = 1.0f;

        if (TakesStones(weapon) && GetActiveTreatment(weapon).Kind is WeaponTreatmentKind.SharpeningStone or WeaponTreatmentKind.WeightStone)
        {
            mod *= TreatmentDamageMod;
        }

        switch (GetModification(weapon))
        {
            case WeaponTreatmentKind.WeightedGrip:
                mod *= WeightedGripDamageMod;
                break;
            case WeaponTreatmentKind.CompositeLimbs:
                mod *= CompositeDamageMod;
                break;
        }

        return mod;
    }

    /// <summary>
    /// The attack speed multiplier from a Balanced or Weighted Grip on the weapon
    /// </summary>
    public static float GetAttackSpeedMod(WorldObject weapon)
    {
        if (weapon == null || !IsWeapon(weapon))
        {
            return 1.0f;
        }

        return GetModification(weapon) switch
        {
            WeaponTreatmentKind.BalancedGrip => BalancedGripSpeedMod,
            WeaponTreatmentKind.WeightedGrip => WeightedGripSpeedMod,
            WeaponTreatmentKind.CompositeLimbs => CompositeSpeedMod,
            _ => 1.0f,
        };
    }

    /// <summary>
    /// True while this hourly treatment is on the weapon
    /// </summary>
    public static bool HasTreatment(WorldObject weapon, WeaponTreatmentKind kind)
    {
        return weapon != null && GetActiveTreatment(weapon).Kind == kind;
    }

    /// <summary>
    /// Slayer's Edge: the damage multiplier against the defender, once the weapon has attuned to its creature type
    /// </summary>
    public static float GetSlayerDamageMod(WorldObject weapon, Creature defender)
    {
        if (defender == null || defender is Player || defender.CreatureType == null)
        {
            return 1.0f;
        }

        var attuned = weapon?.GetProperty(PropertyInt.CraftAttunedCreatureType);

        if (attuned == null || attuned.Value != (int)defender.CreatureType.Value)
        {
            return 1.0f;
        }

        return HasTreatment(weapon, WeaponTreatmentKind.SlayersEdge) ? SlayerDamageMod : 1.0f;
    }

    /// <summary>
    /// Slayer's Edge: attunes the weapon to the creature type of the first monster it damages
    /// </summary>
    public static void OnWeaponDamaged(Player player, WorldObject weapon, Creature defender)
    {
        if (player == null || weapon == null || defender == null || defender is Player || defender.CreatureType == null)
        {
            return;
        }

        if (weapon.GetProperty(PropertyInt.CraftAttunedCreatureType) != null || !HasTreatment(weapon, WeaponTreatmentKind.SlayersEdge))
        {
            return;
        }

        weapon.SetProperty(PropertyInt.CraftAttunedCreatureType, (int)defender.CreatureType.Value);
        _log.Debug("[CRAFTEFFECT] {Player} Slayer's Edge on {Weapon} attunes to {Type}", player.Name, weapon.Name, defender.CreatureType.Value);

        player.Session.Network.EnqueueSend(
            new GameMessageSystemChat($"Your {weapon.Name}'s Slayer's Edge attunes to {defender.CreatureType.Value}.", ChatMessageType.Craft)
        );
    }

    /// <summary>
    /// Rending Stone: the added armor penetration
    /// </summary>
    public static float GetArmorPenetration(WorldObject weapon)
    {
        return HasTreatment(weapon, WeaponTreatmentKind.RendingStone) ? RendingArmorPenetration : 0.0f;
    }

    /// <summary>
    /// Honed Edge: the added critical chance
    /// </summary>
    public static float GetCritChanceBonus(WorldObject weapon)
    {
        return GetModification(weapon) == WeaponTreatmentKind.HonedEdge ? HonedCritChance : 0.0f;
    }

    /// <summary>
    /// Serrated Edge: the chance this weapon's hit makes the target bleed
    /// </summary>
    public static double GetBleedChance(WorldObject weapon)
    {
        return HasTreatment(weapon, WeaponTreatmentKind.SerratedEdge) ? CraftBleedChance : 0.0;
    }

    /// <summary>
    /// Spell Etching: the proc chance multiplier
    /// </summary>
    public static float GetProcChanceMod(WorldObject weapon)
    {
        return GetModification(weapon) == WeaponTreatmentKind.SpellEtching ? EtchingProcChanceMod : 1.0f;
    }

    /// <summary>
    /// Focusing Lens: the added spell critical chance
    /// </summary>
    public static float GetSpellCritChanceBonus(WorldObject caster)
    {
        return GetModification(caster) == WeaponTreatmentKind.FocusingLens ? FocusingLensCritChance : 0.0f;
    }

    /// <summary>
    /// The effect on the player's equipped ammunition, if it has uses left
    /// </summary>
    public static AmmoEffect? GetAmmoEffect(Player player)
    {
        if (player?.GetEquippedAmmo() is not Ammunition { AmmoEffectUsesRemaining: > 0 } ammo)
        {
            return null;
        }

        return (AmmoEffect)(ammo.AmmoEffect ?? 0);
    }

    /// <summary>
    /// Volatile Oil and Siphon Oil: what happens after a spell from the treated caster or weapon damages a monster
    /// </summary>
    public static void OnSpellDamage(Player player, WorldObject weapon, Creature target, Spell spell, float damage, bool fromProc)
    {
        if (player == null || weapon == null || target == null || target is Player || damage <= 0)
        {
            return;
        }

        var (active, _) = GetActiveTreatment(weapon);

        if (active == WeaponTreatmentKind.SiphonOil)
        {
            var mana = (int)Math.Round(damage * SiphonManaShare);

            if (mana > 0)
            {
                player.UpdateVitalDelta(player.Mana, mana);
            }

            _log.Debug("[CRAFTEFFECT] {Player} Siphon Oil returns {Mana} mana from {Damage} spell damage", player.Name, mana, damage);
        }
        else if (active == WeaponTreatmentKind.VolatileOil && spell.School == MagicSchool.WarMagic && !fromProc)
        {
            var splash = damage * VolatileSplashShare;
            var others = CraftSplash.GetSplashTargets(player, target, VolatileSplashRadius);

            foreach (var other in others)
            {
                CraftSplash.Hit(player, other, spell.DamageType, splash, CombatType.Magic);
            }

            _log.Debug("[CRAFTEFFECT] {Player} Volatile Oil splashes {Splash} onto {Count} monsters near {Target}", player.Name, splash, others.Count, target.Name);
        }
    }

    /// <summary>
    /// The mana cost multiplier from Lacquer on the caster
    /// </summary>
    public static float GetManaCostMod(WorldObject caster)
    {
        return GetModification(caster) == WeaponTreatmentKind.Lacquer ? LacquerManaCostMod : 1.0f;
    }

    /// <summary>
    /// The spell damage multiplier from Arcane Oil on the caster, or on the weapon whose proc cast the spell
    /// </summary>
    public static float GetSpellDamageMod(WorldObject weapon)
    {
        return HasTreatment(weapon, WeaponTreatmentKind.ArcaneOil) ? TreatmentDamageMod : 1.0f;
    }

    public static string FormatTime(double seconds)
    {
        var span = TimeSpan.FromSeconds(Math.Ceiling(seconds));

        return span.TotalMinutes >= 1 ? $"{(int)span.TotalMinutes}m {span.Seconds}s" : $"{span.Seconds}s";
    }

    /// <summary>
    /// The appraisal lines for this weapon's modification and treatment
    /// </summary>
    public static string GetAppraisalText(WorldObject weapon)
    {
        var text = "";

        switch (GetModification(weapon))
        {
            case WeaponTreatmentKind.BalancedGrip:
                text += $"Balanced Grip: +{Percent(BalancedGripSpeedMod)} attack speed\n";
                break;
            case WeaponTreatmentKind.WeightedGrip:
                text += $"Weighted Grip: -{Percent(WeightedGripSpeedMod)} attack speed, +{Percent(WeightedGripDamageMod)} damage\n";
                break;
            case WeaponTreatmentKind.Lacquer:
                text += $"Lacquer: -{Percent(LacquerManaCostMod)} spell mana cost\n";
                break;
            case WeaponTreatmentKind.HonedEdge:
                text += $"Honed Edge: +{Math.Round(HonedCritChance * 100)}% critical chance\n";
                break;
            case WeaponTreatmentKind.CompositeLimbs:
                text += $"Composite Limbs: +{Percent(CompositeDamageMod)} damage, -{Percent(CompositeSpeedMod)} attack speed\n";
                break;
            case WeaponTreatmentKind.SpellEtching:
                text += $"Spell Etching: +{Percent(EtchingProcChanceMod)} proc chance\n";
                break;
            case WeaponTreatmentKind.FocusingLens:
                text += $"Focusing Lens: +{Math.Round(FocusingLensCritChance * 100)}% spell critical chance\n";
                break;
        }

        var (active, secondsLeft) = GetActiveTreatment(weapon);

        if (active == WeaponTreatmentKind.ArcaneOil)
        {
            text += $"Arcane Oil: +{Percent(TreatmentDamageMod)} spell damage ({FormatTime(secondsLeft)} left)\n";
        }
        else if (active is WeaponTreatmentKind.SharpeningStone or WeaponTreatmentKind.WeightStone)
        {
            text += $"{GetName(active.Value)}: +{Percent(TreatmentDamageMod)} damage ({FormatTime(secondsLeft)} left)\n";
        }
        else if (active != null)
        {
            var attuned = weapon.GetProperty(PropertyInt.CraftAttunedCreatureType);
            var attunedText = active == WeaponTreatmentKind.SlayersEdge
                ? attuned != null ? $" Attuned to {(CreatureType)attuned.Value}." : " Not attuned yet."
                : "";

            text += $"{GetName(active.Value)}: {GetEffectText(active.Value)}.{attunedText} ({FormatTime(secondsLeft)} left)\n";
        }

        return text;
    }
}
