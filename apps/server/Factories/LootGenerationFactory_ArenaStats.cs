// The stats worn gear has in an arena match: untinkered and unimbued, at the tier for the wearer's level, with the bottom
// roll of its main stats (armor, ward, damage) and the middle roll of everything else. The formulas are the ones loot
// rolls with, as in GetLootItemRollRanges. See daralet-design/systems/arena.md.
using System;
using System.Linq;
using ACE.Database;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.WorldObjects;

namespace ACE.Server.Factories;

public static partial class LootGenerationFactory
{
    /// <summary>
    /// The quality every socketed jewel has in an arena match
    /// </summary>
    internal const int ArenaJewelQuality = 1;

    /// <summary>
    /// What never counts in an arena match: imbues, slayers, and the treatments and modifications crafters put on gear
    /// </summary>
    private static readonly PropertyInt[] ArenaIgnoredInts =
    [
        PropertyInt.ImbuedEffect,
        PropertyInt.ImbuedEffect2,
        PropertyInt.ImbuedEffect3,
        PropertyInt.ImbuedEffect4,
        PropertyInt.ImbuedEffect5,
        PropertyInt.JewelryImbue,
        PropertyInt.SigilTrinketImbue,
        PropertyInt.SlayerCreatureType,
        PropertyInt.ArmorTreatmentKind,
        PropertyInt.InfusionKind,
        PropertyInt.WeaponTreatmentActiveKind,
        PropertyInt.WeaponModificationKind,
        PropertyInt.AmmoEffect,
    ];

    /// <summary>
    /// The six ratings loot jewelry rolls. The rest of an item's ratings are its own.
    /// </summary>
    private static readonly PropertyInt[] ArenaJewelryRatings =
    [
        PropertyInt.GearDamage,
        PropertyInt.GearDamageResist,
        PropertyInt.GearCritDamage,
        PropertyInt.GearCritDamageResist,
        PropertyInt.GearHealingBoost,
        PropertyInt.GearMaxHealth,
    ];

    /// <summary>
    /// The stats an item has in an arena match, worn by someone of this level. Call it while the item has its own stats
    /// (WorldObject.HasMatchStats is false), as they're worked out from them.
    /// </summary>
    public static MatchStats GetArenaStats(WorldObject wo, int wearerLevel)
    {
        var stats = new MatchStats();
        // every loot formula starts at tier 1, and nobody fights below its first level
        var tier = Math.Clamp(TierPower.GetTierForLevel(wearerLevel), 1, 7);

        foreach (var property in ArenaIgnoredInts)
        {
            if (wo.GetProperty(property) != null)
            {
                stats.Ints[property] = null;
            }
        }

        foreach (var socket in Jewel.SocketedJewelDetails)
        {
            if (wo.GetProperty(socket.JewelSocketQualityIntId) != null)
            {
                stats.Ints[socket.JewelSocketQualityIntId] = ArenaJewelQuality;
            }
        }

        if (wo is SigilTrinket trinket)
        {
            AddArenaTrinketStats(trinket, stats);
            return stats;
        }

        if (wo.WeenieType == WeenieType.Ammunition)
        {
            AddArenaAmmoStats(wo, tier, stats);
            return stats;
        }

        switch (wo.ItemType)
        {
            case ItemType.MeleeWeapon:
            case ItemType.MissileWeapon:
            case ItemType.Weapon:
            case ItemType.Caster:
                AddArenaWeaponMainStats(wo, tier, stats);
                AddArenaWeaponMods(wo, tier, stats);
                AddArenaWeaponBonus(wo, tier, stats);
                break;

            case ItemType.Armor:
            case ItemType.Clothing:
                AddArenaArmorLevels(wo, tier, stats);
                AddArenaArmorMods(wo, tier, stats);
                AddArenaArmorRatings(wo, tier, stats);
                break;

            case ItemType.Jewelry:
                AddArenaArmorLevels(wo, tier, stats);
                AddArenaArmorMods(wo, tier, stats);
                AddArenaJewelryRatings(wo, tier, stats);
                break;
        }

        return stats;
    }

    private static Weenie GetArenaWeenie(WorldObject wo)
    {
        return wo.Weenie ?? DatabaseManager.World?.GetCachedWeenie(wo.WeenieClassId);
    }

    private static void AddArenaAmmoStats(WorldObject wo, int tier, MatchStats stats)
    {
        if (wo.Damage is not > 0)
        {
            return;
        }

        const AmmoType bolts = AmmoType.Bolt | AmmoType.BoltCrystal | AmmoType.BoltChorizite;
        const AmmoType darts = AmmoType.Atlatl | AmmoType.AtlatlCrystal | AmmoType.AtlatlChorizite;
        var ammoType = wo.AmmoType ?? AmmoType.Arrow;

        var skill =
            (ammoType & bolts) != 0 ? Skill.Crossbow
            : (ammoType & darts) != 0 ? Skill.MissileWeapons
            : Skill.Bow;

        stats.Ints[PropertyInt.Damage] = TierPower.GetAmmoMaxDamage(skill, tier);
    }

    private static void AddArenaWeaponMainStats(WorldObject wo, int tier, MatchStats stats)
    {
        if (wo.WeenieType == WeenieType.Caster)
        {
            if (wo.ElementalDamageMod != null)
            {
                stats.Floats[PropertyFloat.ElementalDamageMod] = TierPower.GetMultiplierRange(tier).Minimum;
            }

            if (wo.WeaponRestorationSpellsMod != null)
            {
                stats.Floats[PropertyFloat.WeaponRestorationSpellsMod] = IsQuestItemWarCaster(wo)
                    ? TierPower.GetWarRestorationRange(tier).Minimum
                    : TierPower.GetNetherRestorationRange(tier).Minimum;
            }

            if (wo.NumTimesTinkered > 0 && wo.GetProperty(PropertyFloat.BaseManaConversionMod) is { } manaConversion)
            {
                stats.Floats[PropertyFloat.ManaConversionMod] = manaConversion;
            }

            return;
        }

        var weenie = GetArenaWeenie(wo);
        var weaponTime = weenie?.GetProperty(PropertyInt.WeaponTime) ?? GetUntinkeredStat(wo, wo.WeaponTime, wo.GetProperty(PropertyInt.BaseWeaponTime));

        if (wo.WeenieType == WeenieType.MissileLauncher)
        {
            if (wo.DamageMod != null)
            {
                stats.Floats[PropertyFloat.DamageMod] = TierPower.GetMultiplierRange(tier).Minimum;
            }

            if (wo.WeaponTime != null)
            {
                // loot launchers roll up to MaxSpeedBonus faster than their weenie (RollWeaponSpeedMod)
                stats.Ints[PropertyInt.WeaponTime] = (int)Math.Round(weaponTime.Value * (1 - MaxSpeedBonus / 2));
            }

            return;
        }

        if (wo.Damage is not > 0 || wo.WeaponTime == null || wo.DamageVariance == null)
        {
            return;
        }

        var (minimum, _) = GetMeleeDamageRollRange(wo, tier);

        if (minimum <= 0)
        {
            return;
        }

        // the damage range is worked out from the weenie's speed and variance, which loot rolls evenly around
        stats.Ints[PropertyInt.Damage] = Math.Max(1, (int)Math.Round(minimum));
        stats.Ints[PropertyInt.WeaponTime] = weaponTime;
        stats.Floats[PropertyFloat.DamageVariance] = weenie?.GetProperty(PropertyFloat.DamageVariance) ?? wo.DamageVariance;
    }

    /// <summary>
    /// Every attack, magic skill and defense mod the weapon has, at the middle roll (AddLootWeaponModRanges)
    /// </summary>
    private static void AddArenaWeaponMods(WorldObject wo, int tier, MatchStats stats)
    {
        var caster = wo.WeenieType == WeenieType.Caster;

        var offense = GetUntinkeredStat(wo, wo.WeaponOffense, wo.BaseWeaponOffense);
        var warMagic = GetUntinkeredStat(wo, wo.WeaponWarMagicMod, wo.BaseWeaponWarMagicMod);
        var lifeMagic = GetUntinkeredStat(wo, wo.WeaponLifeMagicMod, wo.BaseWeaponLifeMagicMod);
        var physicalDefense = GetUntinkeredStat(wo, wo.WeaponPhysicalDefense, wo.BaseWeaponPhysicalDefense);
        var magicalDefense = GetUntinkeredStat(wo, wo.WeaponMagicalDefense, wo.BaseWeaponMagicalDefense);

        var rolledOffense = caster ? warMagic is > 0 || lifeMagic is > 0 : offense is > 1;
        var rolledDefense = physicalDefense is > 1 || magicalDefense is > 1;
        var multiplier = GetRolledTypesMultiplier(CountTrue(rolledOffense, rolledDefense));

        var median = (double)(LootTables.WeaponBaseOffenseMod * 1.5f + LootTables.WeaponOffenseModBonusPerTier[tier]) * multiplier;
        var staff = caster && GetLootSubtypeBonus(wo) == LootSubtypeBonus.StaffDefense;
        var defense = median + (staff ? LootTables.WeaponDefenseModBonusPerTier[tier] + 0.05 : 0);

        if (warMagic is > 0)
        {
            stats.Floats[PropertyFloat.WeaponWarMagicMod] = median;
        }

        if (lifeMagic is > 0)
        {
            stats.Floats[PropertyFloat.WeaponLifeMagicMod] = median;
        }

        if (offense is > 1)
        {
            stats.Floats[PropertyFloat.WeaponOffense] = 1 + median;
        }

        if (physicalDefense is > 1)
        {
            stats.Floats[PropertyFloat.WeaponPhysicalDefense] = 1 + defense;
        }

        if (magicalDefense is > 1)
        {
            stats.Floats[PropertyFloat.WeaponMagicalDefense] = 1 + defense;
        }
    }

    /// <summary>
    /// The bonus of the weapon's kind at the middle roll (AddLootWeaponSubtypeBonusRange). One it has besides is what its
    /// weenie gives it, or gone.
    /// </summary>
    private static void AddArenaWeaponBonus(WorldObject wo, int tier, MatchStats stats)
    {
        var bonus = GetLootSubtypeBonus(wo);
        var weenie = GetArenaWeenie(wo);

        void Set(PropertyFloat property, LootSubtypeBonus kind, double median)
        {
            if (wo.GetProperty(property) != null)
            {
                stats.Floats[property] = bonus == kind ? median : weenie?.GetProperty(property);
            }
        }

        Set(PropertyFloat.CriticalFrequency, LootSubtypeBonus.CritChance, 0.1 + LootTables.BonusCritChancePerTier[tier] + 0.025);
        Set(PropertyFloat.CriticalMultiplier, LootSubtypeBonus.CritDamage, 1.0 + LootTables.BonusCritMultiplierPerTier[tier] + 0.25);
        Set(PropertyFloat.StaminaCostReductionMod, LootSubtypeBonus.StaminaCostReduction, LootTables.StaminaCostReductionPerTier[tier] + 0.05);

        // cleaving is stored as the share of armor or ward left
        Set(PropertyFloat.IgnoreArmor, LootSubtypeBonus.ArmorCleaving, 0.85);
        Set(PropertyFloat.IgnoreWard, LootSubtypeBonus.WardCleaving, 0.85);
    }

    /// <summary>
    /// The bottom of the armor and ward rolls, for armor, shields, clothing and jewelry
    /// </summary>
    private static void AddArenaArmorLevels(WorldObject wo, int tier, MatchStats stats)
    {
        if (wo.ArmorLevel is > 0)
        {
            stats.Ints[PropertyInt.ArmorLevel] = GetQuestItemArmorLevelRange(wo, tier).Minimum;
        }

        if (wo.WardLevel is > 0)
        {
            stats.Ints[PropertyInt.WardLevel] = GetQuestItemWardLevelRange(wo, tier).Minimum;
        }

        // protections keep their shape, but average 1.0 as they rolled, whatever has been tinkered into them
        var protections = ProtectionProperties.Where(protection => wo.GetProperty(protection) != null).ToArray();
        var mean = protections.Length > 0 ? protections.Average(protection => wo.GetProperty(protection).Value) : 0;

        if (mean > 0)
        {
            foreach (var protection in protections)
            {
                stats.Floats[protection] = wo.GetProperty(protection).Value / mean;
            }
        }
    }

    /// <summary>
    /// Every skill and vital mod the piece has, at the middle roll (AddLootArmorModRanges)
    /// </summary>
    private static void AddArenaArmorMods(WorldObject wo, int tier, MatchStats stats)
    {
        var mods = QuestItemArmorMods
            .Select(mod => mod.Property)
            .Where(property => GetUntinkeredStat(wo, wo.GetProperty(property), wo.GetProperty(GetArmorModSnapshot(property))) is > 0)
            .ToList();

        if (wo.ManaConversionMod is > 0 && wo.ArmorWeightClass == (int)ArmorWeightClass.Cloth)
        {
            mods.Add(PropertyFloat.ManaConversionMod);
        }

        if (mods.Count > 0)
        {
            // jewelry and pieces without a weight class have no mod types of their own: each mod counts as one
            var typeCount = GetLootArmorRolledTypeCount(wo) is > 0 and var rolled ? rolled : mods.Count;
            var miscClothing = wo.ArmorType == (int)LootTables.ArmorType.MiscClothing && wo.ArmorWeightClass == 0;
            var scale = GetRolledTypesMultiplier(typeCount) * (miscClothing ? 0.5 : (wo.ArmorSlots ?? 1) / 10.0);

            var baseMod = LootTables.ArmorBaseSkillMod * (wo.ValidLocations == EquipMask.HeadWear ? 2.0 : 1.0);
            var median = (baseMod * 1.5 + LootTables.ArmorSkillModBonusPerTier[tier]) * scale;

            foreach (var property in mods)
            {
                stats.Floats[property] = median;
            }
        }

        if (wo.ArmorResourcePenalty is { } penalty)
        {
            stats.Floats[PropertyFloat.ArmorResourcePenalty] =
                wo.NumTimesTinkered > 0 && wo.GetProperty(PropertyFloat.BaseArmorResourcePenalty) is { } basePenalty
                    ? basePenalty
                    : penalty - (wo.ArmorResourcePenaltyPatch ?? 0);
        }
    }

    /// <summary>
    /// The two ratings of the piece's weight class, at their average roll, on every piece from tier 5 up and none below.
    /// Each slot rolls a whole number from 0 to (tier - 4), as the top of the range (tier - 3) is only reached by a perfect
    /// roll (GetGearRatingAmount). Heavy armor's crit resist is one more per slot.
    /// </summary>
    private static void AddArenaArmorRatings(WorldObject wo, int tier, MatchStats stats)
    {
        var slots = wo.ArmorSlots ?? 1;
        var average = (tier - 4) / 2.0;

        void SetRating(PropertyInt property, int offset)
        {
            stats.Ints[property] = tier < 5 ? null : (int)Math.Round((average + offset) * slots, MidpointRounding.AwayFromZero);
        }

        switch ((ArmorWeightClass)(wo.ArmorWeightClass ?? 0))
        {
            case ArmorWeightClass.Cloth:
                SetRating(PropertyInt.GearDamage, 0);
                SetRating(PropertyInt.GearHealingBoost, 0);
                break;
            case ArmorWeightClass.Light:
                SetRating(PropertyInt.GearCritDamage, 0);
                SetRating(PropertyInt.GearCrit, 0);
                break;
            case ArmorWeightClass.Heavy:
                SetRating(PropertyInt.GearDamageResist, 0);
                SetRating(PropertyInt.GearCritResist, 1);
                break;
        }
    }

    /// <summary>
    /// The rating a ring, bracelet or necklace has, at the middle roll (AddLootJewelryRanges)
    /// </summary>
    private static void AddArenaJewelryRatings(WorldObject wo, int tier, MatchStats stats)
    {
        var median = wo.ValidLocations is EquipMask.NeckWear ? 3 * tier : (int)(0.75 * tier);

        foreach (var property in ArenaJewelryRatings)
        {
            if (wo.GetProperty(property) is > 0)
            {
                stats.Ints[property] = median;
            }
        }
    }

    /// <summary>
    /// The middle of the ranges a trinket rolls in, whatever its level and tinkers. Its bonus stat (a rating or ward)
    /// doesn't count.
    /// </summary>
    private static void AddArenaTrinketStats(SigilTrinket trinket, MatchStats stats)
    {
        var pace = SigilTrinketConfig.GetPace(trinket);

        void Set(PropertyFloat property, double median)
        {
            if (trinket.GetProperty(property) is > 0)
            {
                stats.Floats[property] = median;
            }
        }

        Set(PropertyFloat.CooldownDuration, (pace.MinCooldown + pace.MaxCooldown) / 2);
        Set(PropertyFloat.SigilTrinketTriggerChance, (pace.MinChance + pace.MaxChance) / 2);
        Set(PropertyFloat.SigilTrinketIntensity, (MinIntensity + MaxIntensity) / 2);
        Set(PropertyFloat.SigilTrinketReductionAmount, (MinReduction + MaxReduction) / 2);

        // two reserved vitals reserve half as much each, and health half as much as the others (GetReservedVital)
        var reserved = (MinReservedVital + MaxReservedVital) / 2;
        var hybrid = CountTrue(
            trinket.SigilTrinketHealthReserved is > 0,
            trinket.SigilTrinketStaminaReserved is > 0,
            trinket.SigilTrinketManaReserved is > 0
        ) > 1 ? 0.5 : 1.0;

        Set(PropertyFloat.SigilTrinketHealthReserved, reserved * hybrid * 0.5);
        Set(PropertyFloat.SigilTrinketStaminaReserved, reserved * hybrid);
        Set(PropertyFloat.SigilTrinketManaReserved, reserved * hybrid);

        // the bonus stat (SigilTrinket.SetSigilTrinketBonusStat)
        foreach (var property in new[] { PropertyInt.GearCrit, PropertyInt.GearCritDamage, PropertyInt.GearDamageResist, PropertyInt.GearMaxHealth, PropertyInt.WardLevel })
        {
            if (trinket.GetProperty(property) != null)
            {
                stats.Ints[property] = null;
            }
        }
    }
}
