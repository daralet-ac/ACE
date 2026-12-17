using System;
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
}

/// <summary>
/// Weapon crafts. A weapon has two slots, and each holds one craft at a time:
/// - Treatment, for an hour: a Sharpening or Weight Stone (more physical damage), or Arcane Oil (more spell damage).
///   Using another treatment while one lasts asks first, then replaces it; using the same one starts its hour again.
/// - Modification, permanent: a Balanced Grip (faster attacks), a Weighted Grip (slower attacks that hit harder),
///   or Lacquer on a caster (cheaper spells). Fitting a different one asks first, then replaces it.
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

    public static WeaponTreatmentKind? GetKind(WorldObject treatment)
    {
        var kind = treatment.GetProperty(PropertyInt.WeaponTreatmentKind);

        return kind is >= (int)WeaponTreatmentKind.SharpeningStone and <= (int)WeaponTreatmentKind.Lacquer
            ? (WeaponTreatmentKind)kind.Value
            : null;
    }

    /// <summary>
    /// True for the permanent crafts (Grips, Lacquer), false for the hourly treatments (stones, Arcane Oil)
    /// </summary>
    public static bool IsModification(WeaponTreatmentKind kind)
    {
        return kind is WeaponTreatmentKind.BalancedGrip or WeaponTreatmentKind.WeightedGrip or WeaponTreatmentKind.Lacquer;
    }

    /// <summary>
    /// The expiration property of an hourly treatment. Both stones share one.
    /// </summary>
    public static PropertyFloat GetExpirationProperty(WeaponTreatmentKind kind)
    {
        return kind == WeaponTreatmentKind.ArcaneOil ? PropertyFloat.ArcaneOilExpiration : PropertyFloat.WeaponStoneExpiration;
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
        switch (kind)
        {
            case WeaponTreatmentKind.SharpeningStone:
                if (!TakesStones(target))
                {
                    return "A sharpening stone can only be used on a melee or thrown weapon.";
                }

                if ((target.W_DamageType & (DamageType.Slash | DamageType.Pierce)) == 0)
                {
                    return "A sharpening stone can only hone a slashing or piercing weapon. Try a weight stone.";
                }

                return null;

            case WeaponTreatmentKind.WeightStone:
                if (!TakesStones(target))
                {
                    return "A weight stone can only be used on a melee or thrown weapon.";
                }

                if ((target.W_DamageType & DamageType.Bludgeon) == 0)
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
        }

        return "That can't be treated.";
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

        return kind is >= (int)WeaponTreatmentKind.BalancedGrip and <= (int)WeaponTreatmentKind.Lacquer
            ? (WeaponTreatmentKind)kind.Value
            : null;
    }

    /// <summary>
    /// The hourly treatment still on this weapon, if any, and how long it has left
    /// </summary>
    public static (WeaponTreatmentKind? Kind, double SecondsLeft) GetActiveTreatment(WorldObject weapon, double? now = null)
    {
        var time = now ?? Time.GetUnixTime();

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
        if (IsModification(kind))
        {
            var current = GetModification(target);

            if (current == null)
            {
                return null;
            }

            return $"The {target.NameWithMaterial} has a {GetName(current.Value)}. The {source.Name} replaces it, and the {GetName(current.Value)} is lost.";
        }

        var (active, secondsLeft) = GetActiveTreatment(target, now);

        if (active == null)
        {
            return null;
        }

        // both stones count as the same treatment, so a sharpening stone refreshes a sharpening stone
        if (GetExpirationProperty(active.Value) == GetExpirationProperty(kind))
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

                var duration = IsModification(kind.Value) ? "from now on" : "for the next hour";

                player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"You apply the {source.Name} to the {target.NameWithMaterial}. {GetEffectText(kind.Value)} {duration}.",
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
        if (IsModification(kind))
        {
            target.SetProperty(PropertyInt.WeaponModificationKind, (int)kind);
            return;
        }

        target.RemoveProperty(PropertyFloat.WeaponStoneExpiration);
        target.RemoveProperty(PropertyFloat.ArcaneOilExpiration);
        target.SetProperty(GetExpirationProperty(kind), now + DurationSeconds);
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

        if (TakesStones(weapon) && GetSecondsRemaining(weapon, WeaponTreatmentKind.SharpeningStone) > 0)
        {
            mod *= TreatmentDamageMod;
        }

        if (GetModification(weapon) == WeaponTreatmentKind.WeightedGrip)
        {
            mod *= WeightedGripDamageMod;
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
            _ => 1.0f,
        };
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
        return GetSecondsRemaining(weapon, WeaponTreatmentKind.ArcaneOil) > 0 ? TreatmentDamageMod : 1.0f;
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
        }

        var (active, secondsLeft) = GetActiveTreatment(weapon);

        if (active == WeaponTreatmentKind.ArcaneOil)
        {
            text += $"Arcane Oil: +{Percent(TreatmentDamageMod)} spell damage ({FormatTime(secondsLeft)} left)\n";
        }
        else if (active != null)
        {
            text += $"{GetName(active.Value)}: +{Percent(TreatmentDamageMod)} damage ({FormatTime(secondsLeft)} left)\n";
        }

        return text;
    }
}
