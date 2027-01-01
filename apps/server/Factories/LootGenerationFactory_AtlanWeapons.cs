using System;
using System.Collections.Generic;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Server.WorldObjects;

namespace ACE.Server.Factories;

public static partial class LootGenerationFactory
{
    /// <summary>
    /// Rolls an Atlan weapon's stats the first time a player gets it, each within its grade (AtlanGrades). The bolt's
    /// chance and the spellcraft are rolled here too but kept aside until a stone goes in, so swapping stones can't
    /// reroll them.
    /// </summary>
    private static void MutateAtlanWeapon(WorldObject wo, int tier)
    {
        var grade = AtlanWeapon.GetGrade(wo);
        var lootQuality = (float)(wo.LootQualityMod ?? 0.0f);

        double Roll((double Low, double High) range) => AtlanGrades.Roll(range, GetDiminishingRoll(null, lootQuality));
        double RollMod() => Roll(AtlanGrades.GetRange(grade, AtlanGrades.ModMaximum));

        if (wo.WeenieType == WeenieType.Caster)
        {
            wo.ElementalDamageMod = Roll(AtlanGrades.GetRange(grade, QuestItemMutation.GetCasterDamageModRange(tier).Max));

            if (wo.WeaponRestorationSpellsMod != null)
            {
                wo.WeaponRestorationSpellsMod = QuestItemMutation.GetCasterRestorationMod(tier, wo.ElementalDamageMod.Value, !IsQuestItemWarCaster(wo));
            }

            wo.SetProperty(PropertyFloat.WeaponWarMagicMod, RollMod());
        }
        else
        {
            if (wo.WeenieType == WeenieType.MissileLauncher)
            {
                wo.DamageMod = Roll(AtlanGrades.GetRange(grade, GetAtlanLauncherDamageRange(wo, tier).Maximum));
            }
            else
            {
                var roll = GetDiminishingRoll(null, lootQuality);

                wo.Damage = RoundDamage(AtlanGrades.Roll(AtlanGrades.GetRange(grade, GetMeleeDamageRollRange(wo, tier).Maximum), roll));
                wo.QuestItemRollQuality = roll;
            }

            wo.SetProperty(PropertyFloat.WeaponOffense, 1 + RollMod());
        }

        SetQuestItemTinks(wo, LootTables.QuestItemWeaponTinksPerTier[tier]);

        wo.SetProperty(PropertyFloat.WeaponPhysicalDefense, 1 + RollMod());
        wo.SetProperty(PropertyFloat.WeaponMagicalDefense, 1 + RollMod());

        var (property, _, specialMaximum) = GetAtlanSpecialProperty(wo, tier);
        var special = Roll(AtlanGrades.GetRange(grade, specialMaximum, GetAtlanSpecialNeutral(property)));
        wo.SetProperty(property, property == PropertyFloat.IgnoreArmor ? 1 - special : special);

        wo.SetProperty(PropertyFloat.AtlanBoltChance, Roll(AtlanGrades.GetRange(grade, GetProcSpellRateRange(wo).max)));

        var spellcraft = Roll(AtlanGrades.GetRange(grade, AtlanGrades.SpellcraftMaximum));
        wo.SetProperty(PropertyInt.AtlanSpellcraft, (int)Math.Round(spellcraft));

        // an empty weapon loses its special property, cleaving, bolt and cantrips
        wo.SpecialPropertiesRequireMana = true;

        wo.SetProperty(PropertyInt.AtlanRollVersion, AtlanGrades.RollVersion);
    }

    /// <summary>
    /// Raises a weapon that rolled in the first, wider ranges to today's. Each stat keeps its place within its grade and
    /// none goes down. Returns false if there was nothing to do.
    /// </summary>
    internal static bool UpgradeAtlanWeaponRolls(WorldObject wo)
    {
        if (!AtlanWeapon.IsAtlanWeapon(wo) || wo.MutableQuestItem || wo.GetProperty(PropertyInt.AtlanRollVersion) >= AtlanGrades.RollVersion)
        {
            return false;
        }

        var grade = AtlanWeapon.GetGrade(wo);
        var tier = GetQuestItemTierIndex(wo);

        double Move(double value, double minimum, double maximum, double neutral = 0) =>
            AtlanGrades.Move(value, AtlanGrades.GetFirstRange(grade, minimum, maximum), AtlanGrades.GetRange(grade, maximum, neutral));

        void MoveMod(PropertyFloat property, double neutral)
        {
            if (wo.GetProperty(property) is { } value)
            {
                var to = AtlanGrades.GetRange(grade, AtlanGrades.ModMaximum);
                wo.SetProperty(property, neutral + AtlanGrades.Move(value - neutral, AtlanGrades.GetFirstModRange(grade), to));
            }
        }

        // the main stats go back to their untinkered values, then take their tinks again
        if (wo.WeenieType == WeenieType.Caster)
        {
            var (minimum, maximum) = QuestItemMutation.GetCasterDamageModRange(tier);
            wo.ElementalDamageMod = Move(wo.BaseElementalDamageMod ?? 0, (minimum + maximum) / 2, maximum);

            if (wo.WeaponRestorationSpellsMod != null)
            {
                wo.WeaponRestorationSpellsMod = QuestItemMutation.GetCasterRestorationMod(tier, wo.ElementalDamageMod.Value, !IsQuestItemWarCaster(wo));
            }

            MoveMod(PropertyFloat.WeaponWarMagicMod, 0);
        }
        else
        {
            if (wo.WeenieType == WeenieType.MissileLauncher)
            {
                var (minimum, maximum) = GetAtlanLauncherDamageRange(wo, tier);
                wo.DamageMod = Move(wo.BaseDamageMod ?? 0, (minimum + maximum) / 2, maximum);
            }
            else
            {
                var range = AtlanGrades.GetRange(grade, GetMeleeDamageRollRange(wo, tier).Maximum);
                wo.Damage = Math.Max(wo.BaseDamage ?? 0, RoundDamage(AtlanGrades.Roll(range, wo.QuestItemRollQuality ?? 0)));
            }

            MoveMod(PropertyFloat.WeaponOffense, 1);
        }

        SetQuestItemTinks(wo, LootTables.QuestItemWeaponTinksPerTier[tier]);

        MoveMod(PropertyFloat.WeaponPhysicalDefense, 1);
        MoveMod(PropertyFloat.WeaponMagicalDefense, 1);

        var (property, specialMinimum, specialMaximum) = GetAtlanSpecialProperty(wo, tier);

        if (wo.GetProperty(property) is { } special)
        {
            var inverted = property == PropertyFloat.IgnoreArmor;
            var moved = Move(inverted ? 1 - special : special, specialMinimum, specialMaximum, GetAtlanSpecialNeutral(property));
            wo.SetProperty(property, inverted ? 1 - moved : moved);
        }

        var (chanceMinimum, chanceMaximum) = GetProcSpellRateRange(wo);
        wo.SetProperty(PropertyFloat.AtlanBoltChance, Move(wo.GetProperty(PropertyFloat.AtlanBoltChance) ?? 0, chanceMinimum, chanceMaximum));

        const double firstSpellcraftMinimum = 300;
        var spellcraft = Move(wo.GetProperty(PropertyInt.AtlanSpellcraft) ?? 0, firstSpellcraftMinimum, AtlanGrades.SpellcraftMaximum);
        wo.SetProperty(PropertyInt.AtlanSpellcraft, (int)Math.Round(spellcraft));

        if (AtlanWeapon.HasStone(wo))
        {
            wo.ResistanceModifier = AtlanGrades.GetElementalCleaving(grade);
            wo.ProcSpellRate = wo.GetProperty(PropertyFloat.AtlanBoltChance);
            wo.ItemSpellcraft = wo.GetProperty(PropertyInt.AtlanSpellcraft);
        }

        wo.SetProperty(PropertyInt.AtlanRollVersion, AtlanGrades.RollVersion);

        return true;
    }

    private static int RoundDamage(double damage)
    {
        return (int)Math.Round(damage, MidpointRounding.AwayFromZero);
    }

    private static (double Minimum, double Maximum) GetAtlanLauncherDamageRange(WorldObject wo, int tier)
    {
        var subtype = (LootTables.WeaponSubtype)(wo.WeaponSubtype ?? 0);
        double minimum = LootTables.GetMissileCasterSubtypeMinimumDamage(subtype, tier);

        return (minimum, minimum + LootTables.GetMissileCasterSubtypeDamageRange(subtype, tier));
    }

    /// <summary>
    /// The special property loot weapons of this type have, with the full range loot rolls it in at this tier
    /// (TryMutateWeaponSubtypeBonuses). Loot tells wands and thrown daggers apart by their WCIDs, which Atlan weapons
    /// don't share.
    /// </summary>
    internal static (PropertyFloat Property, double Minimum, double Maximum) GetAtlanSpecialProperty(WorldObject wo, int tier)
    {
        var index = Math.Clamp(tier, 0, 7);

        var bonus = wo.WeenieType == WeenieType.Caster
            ? LootSubtypeBonus.CritDamage
            : (LootTables.WeaponSubtype)(wo.WeaponSubtype ?? 0) switch
            {
                LootTables.WeaponSubtype.ThrownDagger => LootSubtypeBonus.CritChance,
                LootTables.WeaponSubtype.AtlatlLarge or LootTables.WeaponSubtype.AtlatlSmall => LootSubtypeBonus.CritDamage,
                _ => GetLootSubtypeBonus(wo),
            };

        switch (bonus)
        {
            case LootSubtypeBonus.CritDamage:
                var critDamage = 1.0 + LootTables.BonusCritMultiplierPerTier[index];
                return (PropertyFloat.CriticalMultiplier, critDamage, critDamage + 0.5);
            case LootSubtypeBonus.StaminaCostReduction:
                var staminaCost = (double)LootTables.StaminaCostReductionPerTier[index];
                return (PropertyFloat.StaminaCostReductionMod, staminaCost, staminaCost + 0.1);
            case LootSubtypeBonus.ArmorCleaving:
                // the share of armor ignored; IgnoreArmor holds the share left
                return (PropertyFloat.IgnoreArmor, 0.1, 0.2);
            default:
                var critChance = 0.1 + LootTables.BonusCritChancePerTier[index];
                return (PropertyFloat.CriticalFrequency, critChance, critChance + 0.05);
        }
    }

    /// <summary>
    /// The value of a special property that gives no bonus
    /// </summary>
    private static double GetAtlanSpecialNeutral(PropertyFloat property)
    {
        return property switch
        {
            PropertyFloat.CriticalMultiplier => 1.0,
            PropertyFloat.CriticalFrequency => 0.1,
            _ => 0.0,
        };
    }

    /// <summary>
    /// What an Atlan weapon's stats roll between at its grade, for appraisal. The bolt's chance and the spellcraft are
    /// listed once a stone brings them out.
    /// </summary>
    private static List<QuestItemRollRange> GetAtlanWeaponRollRanges(WorldObject wo, int tier)
    {
        var ranges = new List<QuestItemRollRange>();
        var rolled = !wo.MutableQuestItem;
        var grade = AtlanWeapon.GetGrade(wo);
        var modRange = AtlanGrades.GetRange(grade, AtlanGrades.ModMaximum);
        var tinks = LootTables.QuestItemWeaponTinksPerTier[tier];

        double? Quality(double? value, (double Low, double High) range) =>
            rolled && value != null ? Math.Clamp((value.Value - range.Low) / (range.High - range.Low), 0, 1) : null;

        void Add(string stat, double? value, (double Low, double High) range, Func<double, double> show, bool isPercent = true) =>
            ranges.Add(new(stat, show(range.Low), show(range.High), isPercent, Quality(value, range)));

        void AddTinkedMod(string stat, double? value, double maximum, double tinkPercent) =>
            Add(stat, value, AtlanGrades.GetRange(grade, maximum), mod => (mod + tinks * Salvage.GetModTinkBonus(mod, tinkPercent) - 1) * 100);

        if (wo.WeenieType == WeenieType.Caster)
        {
            var maximum = QuestItemMutation.GetCasterDamageModRange(tier).Max;
            AddTinkedMod("Elemental Damage Bonus", wo.BaseElementalDamageMod, maximum, Salvage.GreenGarnetTinkPercent);
            Add("Bonus to War Magic Skill", wo.WeaponWarMagicMod, modRange, mod => mod * 100);
        }
        else
        {
            if (wo.WeenieType == WeenieType.MissileLauncher)
            {
                var maximum = GetAtlanLauncherDamageRange(wo, tier).Maximum;
                AddTinkedMod("Damage Modifier", wo.BaseDamageMod, maximum, Salvage.MahoganyTinkPercent);
            }
            else
            {
                var (low, high) = AtlanGrades.GetRange(grade, GetMeleeDamageRollRange(wo, tier).Maximum);
                double Tinked(int damage) => damage + tinks * QuestItemMutation.GetPercentTinkBonus(damage, Salvage.IronTinkPercent);

                ranges.Add(new("Damage", Tinked(RoundDamage(low)), Tinked(RoundDamage(high)), false, rolled ? wo.QuestItemRollQuality : null));
            }

            Add("Bonus to Attack Skill", wo.WeaponOffense - 1, modRange, mod => mod * 100);
        }

        Add("Bonus to Physical Defense", wo.WeaponPhysicalDefense - 1, modRange, mod => mod * 100);
        Add("Bonus to Magic Defense", wo.WeaponMagicalDefense - 1, modRange, mod => mod * 100);

        var (property, _, specialMaximum) = GetAtlanSpecialProperty(wo, tier);
        var specialRange = AtlanGrades.GetRange(grade, specialMaximum, GetAtlanSpecialNeutral(property));
        var special = wo.GetProperty(property);

        switch (property)
        {
            case PropertyFloat.CriticalFrequency:
                Add("Biting Strike", special, specialRange, value => (value - 0.1) * 100);
                break;
            case PropertyFloat.CriticalMultiplier:
                Add("Crushing Blow", special, specialRange, value => WorldObject.GetCrushingBlowBonus(value) * 100);
                break;
            case PropertyFloat.StaminaCostReductionMod:
                Add("Stamina Cost Reduction", special, specialRange, value => value * 100);
                break;
            case PropertyFloat.IgnoreArmor:
                Add("Armor Cleaving", 1 - special, specialRange, value => value * 100);
                break;
        }

        if (AtlanWeapon.HasStone(wo))
        {
            Add("Cast on Strike Chance", wo.ProcSpellRate, AtlanGrades.GetRange(grade, GetProcSpellRateRange(wo).max), value => value * 100);
            Add("Spellcraft", wo.ItemSpellcraft, AtlanGrades.GetRange(grade, AtlanGrades.SpellcraftMaximum), value => value, false);
        }

        return ranges;
    }
}
