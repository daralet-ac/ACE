using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Common;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Server.Factories;
using ACE.Server.Factories.Tables;
using ACE.Server.Managers;

namespace ACE.Server.WorldObjects;

/// <summary>
/// A Gearcrafting imbue on a Sigil Trinket (PropertyInt.SigilTrinketImbue). One per trinket, on a fully tinkered one.
/// </summary>
public enum SigilTrinketImbue
{
    None = 0,

    /// <summary>
    /// Sapphire: a trigger has a chance not to start the cooldown
    /// </summary>
    Echo = 1,

    /// <summary>
    /// Ruby: a trigger gives back the vitals the trinket reserves
    /// </summary>
    Siphon = 2,

    /// <summary>
    /// Amber: the spells the trinket casts last longer
    /// </summary>
    Lingering = 3,

    /// <summary>
    /// Diamond: double trigger chance while the wearer's health is low
    /// </summary>
    Desperation = 4,
}

/// <summary>
/// Gearcrafting's tinkers on Sigil Trinkets: three gems that each nudge one of the trinket's stats, and four gems that
/// imbue it. What every tinker added is kept in its own SigilTrinketTinker* property, so the untinker and the
/// Stabilization clamp can take it back out. Loot trinkets are made of one of the five tinker gems, so salvaging a
/// trinket gives back a gem that tinkers trinkets. See daralet-design/crafting/gearcrafting.md.
/// </summary>
public static class TrinketTinkering
{
    /// <summary>
    /// Hematite multiplies the cooldown, so it's worth as much on a Fast trinket as on a Long one
    /// </summary>
    public const double CooldownMultiplierStep = 0.96;
    public const double TriggerChanceStep = 0.05;
    public const double TriggerChanceCap = 1.0;
    public const double ReservedMultiplierStep = 0.90;

    public const double EchoChance = 0.25;
    public const float LingeringDurationMod = 1.5f;
    public const double DesperationHealthFraction = 0.5;
    public const double DesperationTriggerMultiplier = 2.0;

    /// <summary>
    /// The three tinker gems, and what loot trinkets are made of
    /// </summary>
    public static readonly MaterialType[] TinkerGems =
    [
        MaterialType.Hematite,
        MaterialType.TigerEye,
        MaterialType.Bloodstone
    ];

    public static readonly Dictionary<MaterialType, SigilTrinketImbue> ImbueGems = new()
    {
        { MaterialType.Sapphire, SigilTrinketImbue.Echo },
        { MaterialType.Ruby, SigilTrinketImbue.Siphon },
        { MaterialType.Amber, SigilTrinketImbue.Lingering },
        { MaterialType.Diamond, SigilTrinketImbue.Desperation },
    };

    public const string MaterialNames =
        "Hematite, Tiger Eye, Bloodstone, Sapphire, Ruby, Amber or Diamond";

    public static bool IsTrinketTinkerGem(MaterialType? material)
    {
        return material.HasValue && TinkerGems.Contains(material.Value);
    }

    public static bool IsTrinketImbue(MaterialType? material)
    {
        return material.HasValue && ImbueGems.ContainsKey(material.Value);
    }

    public static bool IsTrinketMaterial(MaterialType? material)
    {
        return IsTrinketTinkerGem(material) || IsTrinketImbue(material);
    }

    public static SigilTrinketImbue GetImbue(WorldObject trinket)
    {
        return (SigilTrinketImbue)(trinket.GetProperty(PropertyInt.SigilTrinketImbue) ?? 0);
    }

    public static bool HasImbue(WorldObject trinket, SigilTrinketImbue imbue)
    {
        return imbue != SigilTrinketImbue.None && GetImbue(trinket) == imbue;
    }

    /// <summary>
    /// The shortest cooldown Hematite and level ups can bring this trinket to
    /// </summary>
    public static double CooldownFloor(SigilTrinket trinket)
    {
        return SigilTrinketConfig.GetPace(trinket).CooldownFloor;
    }

    /// <summary>
    /// A random tinker gem, for a loot trinket's material
    /// </summary>
    public static MaterialType RollMaterial()
    {
        return TinkerGems[ThreadSafeRandom.Next(0, TinkerGems.Length - 1)];
    }

    /// <summary>
    /// Why this gem can't go on this trinket, or null when it can
    /// </summary>
    public static string WhyNot(SigilTrinket trinket, MaterialType material)
    {
        if (ImbueGems.ContainsKey(material))
        {
            if (GetImbue(trinket) != SigilTrinketImbue.None)
            {
                return $"The {trinket.Name} has already been imbued.";
            }
            return null;
        }

        switch (material)
        {
            case MaterialType.Hematite:
                if (trinket.CooldownDuration is not > 0)
                {
                    return $"The {trinket.Name} has no cooldown to shorten.";
                }
                if (trinket.CooldownDuration.Value <= CooldownFloor(trinket))
                {
                    return $"The {trinket.Name}'s cooldown can't be made any shorter.";
                }
                return null;

            case MaterialType.TigerEye:
                if (trinket.SigilTrinketTriggerChance is not > 0)
                {
                    return $"The {trinket.Name} has no trigger chance to raise.";
                }
                if (trinket.SigilTrinketTriggerChance.Value >= TriggerChanceCap)
                {
                    return $"The {trinket.Name} already triggers every time.";
                }
                return null;

            case MaterialType.Bloodstone:
                if (!HasReservedVitals(trinket))
                {
                    return $"The {trinket.Name} reserves no vitals to lower.";
                }
                return null;

            default:
                return $"That material can't be applied to the {trinket.Name}.";
        }
    }

    /// <summary>
    /// Applies one gem and returns the text that finishes the "successfully applies ..." line
    /// </summary>
    public static string Apply(SigilTrinket trinket, MaterialType material)
    {
        if (ImbueGems.TryGetValue(material, out var imbue))
        {
            trinket.SetProperty(PropertyInt.SigilTrinketImbue, (int)imbue);
            return $"imbuing it with {imbue}";
        }

        switch (material)
        {
            case MaterialType.Hematite:
            {
                var cooldown = trinket.CooldownDuration ?? 0;
                var step = Math.Clamp(cooldown - CooldownFloor(trinket), 0, cooldown * (1 - CooldownMultiplierStep));
                trinket.CooldownDuration = cooldown - step;
                Add(trinket, PropertyFloat.SigilTrinketTinkerCooldown, step);
                return $"shortening its cooldown by {step:0.##} seconds";
            }

            case MaterialType.TigerEye:
            {
                var chance = trinket.SigilTrinketTriggerChance ?? 0;
                var step = Math.Clamp(TriggerChanceCap - chance, 0, TriggerChanceStep);
                trinket.SigilTrinketTriggerChance = chance + step;
                Add(trinket, PropertyFloat.SigilTrinketTinkerTriggerChance, step);
                return $"raising its trigger chance by {step * 100:0.#}%";
            }

            case MaterialType.Bloodstone:
            {
                MultiplyReserved(trinket, ReservedMultiplierStep);
                var multiplier = trinket.GetProperty(PropertyFloat.SigilTrinketTinkerReservedMultiplier) ?? 1.0;
                trinket.SetProperty(PropertyFloat.SigilTrinketTinkerReservedMultiplier, multiplier * ReservedMultiplierStep);
                return $"lowering the vitals it reserves by {(1 - ReservedMultiplierStep) * 100:0.#}%";
            }
        }

        return "";
    }

    /// <summary>
    /// Takes every Gearcrafting tinker and the imbue back off the trinket, for the untinker
    /// </summary>
    public static void Revert(SigilTrinket trinket)
    {
        RemoveTinkerParts(trinket);

        trinket.RemoveProperty(PropertyFloat.SigilTrinketTinkerCooldown);
        trinket.RemoveProperty(PropertyFloat.SigilTrinketTinkerTriggerChance);
        trinket.RemoveProperty(PropertyFloat.SigilTrinketTinkerReservedMultiplier);
        trinket.RemoveProperty(PropertyInt.SigilTrinketImbue);
    }

    /// <summary>
    /// Whether an Echo trinket's trigger skips its cooldown this time
    /// </summary>
    public static bool RollEcho(SigilTrinket trinket)
    {
        return HasImbue(trinket, SigilTrinketImbue.Echo) && ThreadSafeRandom.Next(0.0f, 1.0f) < EchoChance;
    }

    /// <summary>
    /// The trigger chance to roll against: doubled (up to 100%) for a Desperation trinket while the wearer's health is
    /// under 50%
    /// </summary>
    public static double EffectiveTriggerChance(SigilTrinket trinket, Creature wearer)
    {
        var chance = trinket.SigilTrinketTriggerChance ?? 0;

        if (HasImbue(trinket, SigilTrinketImbue.Desperation) && wearer != null && wearer.Health.MaxValue > 0)
        {
            var healthFraction = (double)wearer.Health.Current / wearer.Health.MaxValue;
            if (healthFraction < DesperationHealthFraction)
            {
                chance = Math.Min(TriggerChanceCap, chance * DesperationTriggerMultiplier);
            }
        }

        return chance;
    }

    /// <summary>
    /// A Siphon trinket's trigger gives back each vital it reserves: the reserved share of the vital's maximum, halved
    /// on a Fast trinket and doubled on a Long one
    /// </summary>
    public static void ApplySiphon(SigilTrinket trinket, Player player)
    {
        if (player == null || !HasImbue(trinket, SigilTrinketImbue.Siphon))
        {
            return;
        }

        var share = SigilTrinketConfig.GetPace(trinket).SiphonShare;

        Restore(player, player.Health, trinket.SigilTrinketHealthReserved * share);
        Restore(player, player.Stamina, trinket.SigilTrinketStaminaReserved * share);
        Restore(player, player.Mana, trinket.SigilTrinketManaReserved * share);
    }

    private static void Restore(Player player, ACE.Server.WorldObjects.Entity.CreatureVital vital, double? reserved)
    {
        if (reserved is not > 0)
        {
            return;
        }

        var amount = (int)Math.Round(vital.MaxValue * reserved.Value);

        if (amount > 0)
        {
            player.UpdateVitalDelta(vital, amount);
        }
    }

    /// <summary>
    /// Takes the tinkered amounts out of the trinket's stats, leaving the stored amounts in place for
    /// RestoreTinkerParts. The Stabilization clamp works on the rolled stats between the two.
    /// </summary>
    public static void RemoveTinkerParts(SigilTrinket trinket)
    {
        var cooldown = trinket.GetProperty(PropertyFloat.SigilTrinketTinkerCooldown) ?? 0;
        if (cooldown != 0 && trinket.CooldownDuration.HasValue)
        {
            trinket.CooldownDuration += cooldown;
        }

        var chance = trinket.GetProperty(PropertyFloat.SigilTrinketTinkerTriggerChance) ?? 0;
        if (chance != 0 && trinket.SigilTrinketTriggerChance.HasValue)
        {
            trinket.SigilTrinketTriggerChance = Math.Max(0, trinket.SigilTrinketTriggerChance.Value - chance);
        }

        var multiplier = trinket.GetProperty(PropertyFloat.SigilTrinketTinkerReservedMultiplier) ?? 1.0;
        if (multiplier > 0 && multiplier != 1.0)
        {
            MultiplyReserved(trinket, 1.0 / multiplier);
        }
    }

    /// <summary>
    /// Puts the stored tinker amounts back on after RemoveTinkerParts
    /// </summary>
    public static void RestoreTinkerParts(SigilTrinket trinket)
    {
        var cooldown = trinket.GetProperty(PropertyFloat.SigilTrinketTinkerCooldown) ?? 0;
        if (cooldown != 0 && trinket.CooldownDuration.HasValue)
        {
            trinket.CooldownDuration = Math.Max(CooldownFloor(trinket), trinket.CooldownDuration.Value - cooldown);
        }

        var chance = trinket.GetProperty(PropertyFloat.SigilTrinketTinkerTriggerChance) ?? 0;
        if (chance != 0 && trinket.SigilTrinketTriggerChance is > 0)
        {
            trinket.SigilTrinketTriggerChance = Math.Min(TriggerChanceCap, trinket.SigilTrinketTriggerChance.Value + chance);
        }

        var multiplier = trinket.GetProperty(PropertyFloat.SigilTrinketTinkerReservedMultiplier) ?? 1.0;
        if (multiplier > 0 && multiplier != 1.0)
        {
            MultiplyReserved(trinket, multiplier);
        }
    }

    /// <summary>
    /// The loot tier (0-7) whose required level is this one; the highest tier at or under it
    /// </summary>
    public static int TierFromRequiredLevel(int requiredLevel)
    {
        var tier = 0;

        for (var t = 0; t <= 7; t++)
        {
            if (LootGenerationFactory.GetRequiredLevelPerTier(t) <= requiredLevel)
            {
                tier = t;
            }
        }

        return tier;
    }

    /// <summary>
    /// Brings a trinket from before Gearcrafting up to date: a workmanship, rolled for the tier its level requirement
    /// says it dropped at, and a tinker gem for its material, so it can be tinkered and salvaged. Trinkets with no
    /// level requirement (vendor and quest trinkets) get neither.
    /// </summary>
    public static void MigrateGearcrafting(SigilTrinket trinket)
    {
        if (trinket.WieldDifficulty2 is not > 0 || trinket.WieldRequirements2 != WieldRequirement.Level)
        {
            return;
        }

        if (trinket.ItemWorkmanship == null)
        {
            var tier = TierFromRequiredLevel(trinket.WieldDifficulty2.Value);
            trinket.ItemWorkmanship = WorkmanshipChance.Roll(tier);
        }

        if (trinket.MaterialType == null)
        {
            trinket.MaterialType = RollMaterial();
        }
    }

    /// <summary>
    /// The trigger chance a trinket gains from an average level up
    /// </summary>
    private const double AverageLevelUpChance = 0.02;

    /// <summary>
    /// Moves a trinket to its effect's pace, if it was rolled for another one or from before there were paces: the cooldown
    /// scales with the range, and the trigger chance roll is as good in the new range as it was in the old. Level ups and
    /// tinkers are kept. Does nothing to a trinket that's already at its effect's pace.
    /// </summary>
    public static void MigratePace(SigilTrinket trinket)
    {
        if (!SigilTrinketConfig.TryGetConfig(trinket, out var config))
        {
            return;
        }

        var pace = config.Pace;
        var storedPace = trinket.GetProperty(PropertyInt.SigilTrinketPace);
        if (storedPace == (int)pace.Type)
        {
            return;
        }

        var oldPace = SigilTrinketPace.All.FirstOrDefault(p => (int)p.Type == storedPace);
        var old = oldPace != null
            ? new SigilTrinketConfig.RolledRanges(oldPace.MaxCooldown, oldPace.MinChance, oldPace.MaxChance)
            : SigilTrinketConfig.GetRangesBeforePaces(config);

        if (trinket.CooldownDuration is > 0)
        {
            var scale = pace.MaxCooldown / old.MaxCooldown;
            trinket.CooldownDuration *= scale;

            if (trinket.GetProperty(PropertyFloat.SigilTrinketTinkerCooldown) is { } tinkered)
            {
                trinket.SetProperty(PropertyFloat.SigilTrinketTinkerCooldown, tinkered * scale);
            }
        }

        if (trinket.SigilTrinketTriggerChance is > 0)
        {
            var gained = (trinket.ItemLevel ?? 0) * AverageLevelUpChance
                + (trinket.GetProperty(PropertyFloat.SigilTrinketTinkerTriggerChance) ?? 0);

            var roll = (trinket.SigilTrinketTriggerChance.Value - gained - old.WorstChance) / (old.BestChance - old.WorstChance);
            var chance = pace.MinChance + (pace.MaxChance - pace.MinChance) * Math.Clamp(roll, 0, 1);

            trinket.SigilTrinketTriggerChance = Math.Min(TriggerChanceCap, chance + gained);
        }

        var oldUses = oldPace?.UsesMultiplier ?? 1;
        if (oldUses != pace.UsesMultiplier)
        {
            // rounded up, so a trinket's last use isn't lost
            trinket.MaxStructure = (ushort?)Math.Ceiling((trinket.MaxStructure ?? 0) * pace.UsesMultiplier / oldUses);
            trinket.Structure = (ushort?)Math.Ceiling((trinket.Structure ?? 0) * pace.UsesMultiplier / oldUses);
        }

        // the effect's description may have changed with it
        if (!string.IsNullOrEmpty(config.UseText))
        {
            trinket.Use = config.UseText;
        }

        trinket.SetProperty(PropertyInt.SigilTrinketPace, (int)pace.Type);
    }

    /// <summary>
    /// Makes a War Magic scarab of Duplication or Shielding the shared one, so Life Magic can wield and trigger it too
    /// </summary>
    public static void MigrateSharedScarab(SigilTrinket trinket)
    {
        if (
            trinket.SigilTrinketType != (int)SigilTrinketType.Scarab
            || SigilTrinketConfig.GetSharedScarabEffect(trinket.AllowedSpecializedSkills, trinket.SigilTrinketEffectId)
                is not { } effect
        )
        {
            return;
        }

        trinket.SigilTrinketEffectId = (int)effect;
        trinket.AllowedSpecializedSkills = [Skill.LifeMagic, Skill.WarMagic];

        if (SigilTrinketConfig.TryGetConfig(trinket, out var config))
        {
            trinket.Use = config.UseText;
        }
    }

    /// <summary>
    /// Gives Goggles their effect's current color. Exposure, Avoidance and Treachery had colors that others have now, and a
    /// trinket keeps the one it was made with.
    /// </summary>
    public static void MigrateGogglesColor(SigilTrinket trinket)
    {
        if (
            trinket.SigilTrinketType != (int)SigilTrinketType.Goggles
            || !SigilTrinketConfig.TryGetConfig(trinket, out var config)
        )
        {
            return;
        }

        var icon = SigilTrinketConfig.IconColorIds[(int)SigilTrinketType.Goggles][config.IconColorKey];
        if (trinket.IconId == icon)
        {
            return;
        }

        trinket.IconId = icon;
        trinket.PaletteTemplate = SigilTrinketConfig.PaletteTemplateColors[config.PaletteKey];
    }

    private static bool HasReservedVitals(SigilTrinket trinket)
    {
        return trinket.SigilTrinketHealthReserved is > 0
            || trinket.SigilTrinketStaminaReserved is > 0
            || trinket.SigilTrinketManaReserved is > 0;
    }

    private static void MultiplyReserved(SigilTrinket trinket, double factor)
    {
        if (trinket.SigilTrinketHealthReserved is > 0)
        {
            trinket.SigilTrinketHealthReserved *= factor;
        }

        if (trinket.SigilTrinketStaminaReserved is > 0)
        {
            trinket.SigilTrinketStaminaReserved *= factor;
        }

        if (trinket.SigilTrinketManaReserved is > 0)
        {
            trinket.SigilTrinketManaReserved *= factor;
        }
    }

    private static void Add(WorldObject item, PropertyFloat property, double amount)
    {
        item.SetProperty(property, (item.GetProperty(property) ?? 0) + amount);
    }
}
