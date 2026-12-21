using System;
using ACE.Entity.Enum;
using MT = ACE.Entity.Enum.MaterialType;

namespace ACE.Server.WorldObjects;

/// <summary>
/// What a tinker does, for the weapon, launcher, caster and armor salvages (the 2026-12-19 rework). Every material gives
/// the same main bonus for its item kind plus one secondary:
///   Weaponsmithing (melee and thrown): +5% Damage, and Copper Attack, Brass Physical Defense, Silver Magic Defense or
///   Pyreal faster Weapon Time. Iron is the pure one, +7.5% Damage and 2.5% slower Weapon Time.
///   Woodworking (launchers): +5% Damage modifier, and Pine Attack, Oak Weapon Time, Teak Physical Defense or Ebony
///   Magic Defense. Mahogany is the pure one, +7.5% Damage modifier and 2.5% slower Weapon Time.
///   Spellcrafting (casters): +5% Elemental Damage and Restoration modifiers, and Green Garnet War Magic, Lavender Jade
///   Life Magic, Malachite Physical Defense, Amethyst Magic Defense or Opal Mana Conversion.
///   Armorsmithing (Heavy), Leatherworking (Light), Weaving (Cloth): +5% Armor and Ward, and a per-slot secondary, by row:
///   Steel/Leather/Linen pure (+7.5% Armor and Ward, and a higher stamina/mana cost penalty), Bronze/Armoredillo Attack
///   and Two-Handed/Dual Wield (Shield instead on an item that has a Shield modifier or is a shield), Velvet War Magic
///   and Silk Life Magic with Mana Conversion, Brass Physical and Magic Defense, then Perception and Deception each
///   paired with the kind's regeneration: Silver/Gold with Health (Heavy), Mattekar/Gromnie with Stamina (Light),
///   Wool/Satin with Mana (Cloth). Reedshark (Light) raises Run alone, at twice the per-slot rate. Each kind's secondaries are mods its loot rolls (LootGenerationFactory_Clothing).
///   Brass and Silver are shared: Weaponsmithing on weapons, Armorsmithing on Heavy armor (SkillFor).
/// The percentages of Damage, Armor and Ward are of the untinkered value (the Base snapshot), as before.
/// </summary>
public static class TinkerEffects
{
    public const double DamagePercent = 0.05;
    public const double PureDamagePercent = 0.075;
    public const double ModPercent = 0.05;
    public const double SecondaryPercent = 0.025;
    public const double ArmorPercent = 0.05;
    public const double WardPercent = 0.05;
    public const double PureArmorPercent = 0.075;
    public const double SkillModPerSlot = 0.00125;

    /// <summary>
    /// Reedshark's Run modifier per armor slot: one mod instead of a pair, so twice SkillModPerSlot
    /// </summary>
    public const double RunModPerSlot = SkillModPerSlot * 2;

    /// <summary>
    /// The stamina/mana cost penalty the pure armor tinkers (Steel, Leather, Linen) add, per armor slot
    /// </summary>
    public const double PureResourcePenaltyPerSlot = 0.005;

    public static bool IsWeaponMetal(MT material) =>
        material is MT.Iron or MT.Copper or MT.Brass or MT.Silver or MT.Pyreal;

    public static bool IsArmorMetal(MT material) => material is MT.Steel or MT.Bronze or MT.Brass or MT.Silver or MT.Gold;

    /// <summary>
    /// The skill a tinker uses: TinkeringTarget's, except that Brass and Silver (Weaponsmithing there) use Armorsmithing on
    /// Heavy armor
    /// </summary>
    public static Skill SkillFor(Skill skill, MT material, WorldObject target)
    {
        if (
            skill == Skill.Weaponsmithing
            && IsArmorMetal(material)
            && target.ArmorWeightClass == (int)ArmorWeightClass.Heavy
        )
        {
            return Skill.Armorsmithing;
        }

        return skill;
    }

    /// <summary>
    /// Whether a metal goes on this item as armor (Heavy armor) rather than as a weapon
    /// </summary>
    public static bool TinkersAsArmor(MT material, WorldObject target) =>
        IsArmorMetal(material) && (!IsWeaponMetal(material) || target.ArmorWeightClass == (int)ArmorWeightClass.Heavy);

    public static bool IsArmorSalvage(MT material) =>
        IsArmorMetal(material)
        || material
            is MT.Leather
                or MT.ArmoredilloHide
                or MT.ReedSharkHide
                or MT.GromnieHide
                or MT.MattekarHide
                or MT.Linen
                or MT.Velvet
                or MT.Silk
                or MT.Wool
                or MT.Satin;

    /// <summary>
    /// Jewelcrafting's gems that give jewelry Ward and a skill modifier, as armor tinks do per slot; a piece counts as one
    /// slot. White Jade (Ward alone) is in Salvage.HandleTinkering.
    /// </summary>
    public static bool IsJewelryGem(MT material) => material is MT.Carnelian or MT.LapisLazuli or MT.Onyx or MT.Citrine or MT.Moonstone;

    public const double JewelryWardPercent = 0.02;

    /// <summary>
    /// Carnelian Attack, Lapis Lazuli War and Life Magic, Onyx Physical and Magic Defense, Citrine all three
    /// regenerations, Moonstone Mana Conversion: +2% of the untinkered Ward, and SkillModPerSlot to each modifier
    /// </summary>
    public static string TinkerJewelry(WorldObject target, MT material)
    {
        var text = "";

        if (target.WardLevel != null)
        {
            var wardBonus = Salvage.GetWardTinkBonus(target, JewelryWardPercent);
            target.WardLevel += wardBonus;
            text = $"raising its Ward Level by {wardBonus}, and ";
        }
        else
        {
            text = "raising ";
        }

        var skillMod = SkillModPerSlot;
        var skillText = $"{skillMod * 100:0.###}%";

        switch (material)
        {
            case MT.Carnelian:
                target.ArmorAttackMod = Plus(target.ArmorAttackMod, skillMod);
                return $"{text}its Attack modifier by {skillText}";
            case MT.LapisLazuli:
                target.ArmorWarMagicMod = Plus(target.ArmorWarMagicMod, skillMod);
                target.ArmorLifeMagicMod = Plus(target.ArmorLifeMagicMod, skillMod);
                return $"{text}its War Magic and Life Magic modifiers by {skillText}";
            case MT.Onyx:
                target.ArmorPhysicalDefMod = Plus(target.ArmorPhysicalDefMod, skillMod);
                target.ArmorMagicDefMod = Plus(target.ArmorMagicDefMod, skillMod);
                return $"{text}its Physical Defense and Magic Defense modifiers by {skillText}";
            case MT.Moonstone:
                target.ManaConversionMod = Plus(target.ManaConversionMod, skillMod);
                return $"{text}its Mana Conversion modifier by {skillText}";
            case MT.Citrine:
                target.ArmorHealthRegenMod = Plus(target.ArmorHealthRegenMod, skillMod);
                target.ArmorStaminaRegenMod = Plus(target.ArmorStaminaRegenMod, skillMod);
                target.ArmorManaRegenMod = Plus(target.ArmorManaRegenMod, skillMod);
                return $"{text}its Health, Stamina and Mana Regeneration modifiers by {skillText}";
        }

        return "";
    }

    public static bool IsWood(MT material) => material is MT.Mahogany or MT.Pine or MT.Oak or MT.Teak or MT.Ebony;

    public static bool IsCasterGem(MT material) =>
        material is MT.GreenGarnet or MT.LavenderJade or MT.Malachite or MT.Amethyst or MT.Opal;

    /// <summary>
    /// Whether this Spellcrafting gem has something to raise on this caster: an Elemental Damage or a Restoration
    /// modifier
    /// </summary>
    public static bool CanTinkerCaster(WorldObject target, MT material)
    {
        return IsCasterGem(material) && (target.ElementalDamageMod.HasValue || target.WeaponRestorationSpellsMod.HasValue);
    }

    /// <summary>
    /// Melee and thrown weapons: +5% Damage and the metal's 2.5% secondary, or +7.5% Damage and 2.5% slower Weapon Time
    /// for Iron
    /// </summary>
    public static string TinkerWeapon(WorldObject target, MT material)
    {
        var damageBonus = PercentOf(target.BaseDamage ?? target.Damage ?? 0, material == MT.Iron ? PureDamagePercent : DamagePercent);
        target.Damage = (target.Damage ?? 0) + damageBonus;

        var secondary = material switch
        {
            MT.Copper => RaiseAttack(target),
            MT.Brass => RaisePhysicalDefense(target),
            MT.Silver => RaiseMagicDefense(target),
            MT.Pyreal => LowerWeaponTime(target),
            MT.Iron => RaiseWeaponTime(target),
            _ => null,
        };

        return secondary == null ? $"raising its Damage by {damageBonus}" : $"raising its Damage by {damageBonus} and {secondary}";
    }

    /// <summary>
    /// Missile launchers: +5% Damage modifier and the wood's 2.5% secondary, or +7.5% Damage modifier and 2.5% slower
    /// Weapon Time for Mahogany
    /// </summary>
    public static string TinkerLauncher(WorldObject target, MT material)
    {
        var pure = material == MT.Mahogany;
        var damageModBonus = Salvage.GetModTinkBonus(target.BaseDamageMod, pure ? Salvage.MahoganyTinkPercent : ModPercent);
        target.DamageMod = (target.DamageMod ?? 1.0) + damageModBonus;

        var damageText = $"raising its Damage modifier by {Salvage.FormatModTinkBonus(damageModBonus)}";

        var secondary = material switch
        {
            MT.Pine => RaiseAttack(target),
            MT.Oak => LowerWeaponTime(target),
            MT.Teak => RaisePhysicalDefense(target),
            MT.Ebony => RaiseMagicDefense(target),
            MT.Mahogany => RaiseWeaponTime(target),
            _ => null,
        };

        return secondary == null ? damageText : $"{damageText} and {secondary}";
    }

    /// <summary>
    /// Casters: +5% of the Elemental Damage and Restoration modifiers it has, and the gem's 2.5% secondary
    /// </summary>
    public static string TinkerCaster(WorldObject target, MT material)
    {
        var raiseElemental = target.ElementalDamageMod.HasValue;
        var raiseRestoration = target.WeaponRestorationSpellsMod.HasValue;
        var percent = ModPercent;

        var parts = new System.Collections.Generic.List<string>();

        if (raiseElemental)
        {
            var bonus = Salvage.GetModTinkBonus(target.BaseElementalDamageMod, percent);
            target.ElementalDamageMod = (target.ElementalDamageMod ?? 0.0) + bonus;
            parts.Add($"its Elemental Damage modifier by {Salvage.FormatModTinkBonus(bonus)}");
        }

        if (raiseRestoration)
        {
            var bonus = Salvage.GetModTinkBonus(target.BaseWeaponRestorationSpellsMod, percent);
            target.WeaponRestorationSpellsMod = (target.WeaponRestorationSpellsMod ?? 0.0) + bonus;
            parts.Add($"its Restoration modifier by {Salvage.FormatModTinkBonus(bonus)}");
        }

        var text = parts.Count > 0 ? "raising " + string.Join(" and ", parts) : "";

        var secondary = material switch
        {
            MT.GreenGarnet => RaiseWarMagic(target),
            MT.LavenderJade => RaiseLifeMagic(target),
            MT.Malachite => RaisePhysicalDefense(target),
            MT.Amethyst => RaiseMagicDefense(target),
            MT.Opal => RaiseManaConversion(target),
            _ => null,
        };

        if (secondary == null)
        {
            return text;
        }

        return text.Length > 0 ? $"{text}, and {secondary}" : secondary;
    }

    /// <summary>
    /// Heavy, Light and Cloth armor: +5% Armor and Ward and the material's per-slot secondary, or +7.5% Armor and Ward
    /// and a higher stamina/mana cost penalty for Steel, Leather and Linen
    /// </summary>
    public static string TinkerArmor(WorldObject target, MT material, int armorSlots)
    {
        var pure = material is MT.Steel or MT.Leather or MT.Linen;
        var armorPercent = pure ? PureArmorPercent : ArmorPercent;
        var wardPercent = pure ? PureArmorPercent : WardPercent;

        var armorBonus = PercentOf(target.BaseArmor ?? target.ArmorLevel ?? 0, armorPercent);
        target.ArmorLevel = (target.ArmorLevel ?? 0) + armorBonus;

        var text = $"raising its Armor by {armorBonus}";

        if (target.WardLevel != null)
        {
            var wardBonus = Salvage.GetWardTinkBonus(target, wardPercent);
            target.WardLevel += wardBonus;
            text += $" and its Ward Level by {wardBonus}";
        }

        var skillMod = SkillModPerSlot * armorSlots;
        var skillText = $"{skillMod * 100:0.###}%";

        if (pure)
        {
            var penalty = PureResourcePenaltyPerSlot * armorSlots;
            target.ArmorResourcePenalty = Plus(target.ArmorResourcePenalty, penalty);
            return $"{text}, and its stamina/mana cost penalty by {penalty * 100:0.###}%";
        }

        switch (material)
        {
            // offense: Attack and the kind's combat style, or Shield on an item with a Shield modifier or a shield
            case MT.Bronze:
            case MT.ArmoredilloHide:
                target.ArmorAttackMod = Plus(target.ArmorAttackMod, skillMod);
                if (UsesShieldMod(target))
                {
                    target.ArmorShieldMod = Plus(target.ArmorShieldMod, skillMod);
                    return $"{text}, and its Attack and Shield modifiers by {skillText}";
                }
                if (material == MT.Bronze)
                {
                    target.ArmorTwohandedCombatMod = Plus(target.ArmorTwohandedCombatMod, skillMod);
                    return $"{text}, and its Attack and Two-Handed Combat modifiers by {skillText}";
                }
                target.ArmorDualWieldMod = Plus(target.ArmorDualWieldMod, skillMod);
                return $"{text}, and its Attack and Dual Wield modifiers by {skillText}";

            // magic schools with Mana Conversion (Cloth)
            case MT.Velvet:
                target.ArmorWarMagicMod = Plus(target.ArmorWarMagicMod, skillMod);
                target.ManaConversionMod = Plus(target.ManaConversionMod, skillMod);
                return $"{text}, and its War Magic and Mana Conversion modifiers by {skillText}";
            case MT.Silk:
                target.ArmorLifeMagicMod = Plus(target.ArmorLifeMagicMod, skillMod);
                target.ManaConversionMod = Plus(target.ManaConversionMod, skillMod);
                return $"{text}, and its Life Magic and Mana Conversion modifiers by {skillText}";

            // both defenses (Heavy)
            case MT.Brass:
                target.ArmorPhysicalDefMod = Plus(target.ArmorPhysicalDefMod, skillMod);
                target.ArmorMagicDefMod = Plus(target.ArmorMagicDefMod, skillMod);
                return $"{text}, and its Physical Defense and Magic Defense modifiers by {skillText}";

            // Perception or Deception, paired with the armor kind's regeneration
            case MT.Silver:
                return PairWithRegen(target, text, skillMod, skillText, perception: false, PropertyRegen.Health);
            case MT.Gold:
                return PairWithRegen(target, text, skillMod, skillText, perception: true, PropertyRegen.Health);
            case MT.MattekarHide:
                return PairWithRegen(target, text, skillMod, skillText, perception: true, PropertyRegen.Stamina);

            // Run alone (Light)
            case MT.ReedSharkHide:
                var runMod = RunModPerSlot * armorSlots;
                target.ArmorRunMod = Plus(target.ArmorRunMod, runMod);
                return $"{text}, and its Run modifier by {runMod * 100:0.###}%";
            case MT.GromnieHide:
                return PairWithRegen(target, text, skillMod, skillText, perception: false, PropertyRegen.Stamina);
            case MT.Wool:
                return PairWithRegen(target, text, skillMod, skillText, perception: true, PropertyRegen.Mana);
            case MT.Satin:
                return PairWithRegen(target, text, skillMod, skillText, perception: false, PropertyRegen.Mana);
        }

        return text;
    }

    private enum PropertyRegen
    {
        Health,
        Stamina,
        Mana,
    }

    /// <summary>
    /// Whether the offense tinkers raise Shield on this item: it is a shield or already has a Shield modifier
    /// </summary>
    public static bool UsesShieldMod(WorldObject target) => target.IsShield || (target.ArmorShieldMod ?? 0) > 0;

    private static string PairWithRegen(
        WorldObject target,
        string text,
        double skillMod,
        string skillText,
        bool perception,
        PropertyRegen regen
    )
    {
        if (perception)
        {
            target.ArmorPerceptionMod = Plus(target.ArmorPerceptionMod, skillMod);
        }
        else
        {
            target.ArmorDeceptionMod = Plus(target.ArmorDeceptionMod, skillMod);
        }

        switch (regen)
        {
            case PropertyRegen.Health:
                target.ArmorHealthRegenMod = Plus(target.ArmorHealthRegenMod, skillMod);
                break;
            case PropertyRegen.Stamina:
                target.ArmorStaminaRegenMod = Plus(target.ArmorStaminaRegenMod, skillMod);
                break;
            default:
                target.ArmorManaRegenMod = Plus(target.ArmorManaRegenMod, skillMod);
                break;
        }

        var skillName = perception ? "Perception" : "Deception";
        return $"{text}, and its {skillName} and {regen} Regeneration modifiers by {skillText}";
    }

    private static string RaiseAttack(WorldObject target)
    {
        target.WeaponOffense = (target.WeaponOffense ?? 1.0) + SecondaryPercent;
        return "its Attack modifier by 2.5%";
    }

    private static string RaisePhysicalDefense(WorldObject target)
    {
        target.WeaponPhysicalDefense = (target.WeaponPhysicalDefense ?? 1.0) + SecondaryPercent;
        return "its Physical Defense modifier by 2.5%";
    }

    private static string RaiseMagicDefense(WorldObject target)
    {
        target.WeaponMagicalDefense = (target.WeaponMagicalDefense ?? 1.0) + SecondaryPercent;
        return "its Magic Defense modifier by 2.5%";
    }

    private static string RaiseManaConversion(WorldObject target)
    {
        target.ManaConversionMod = (target.ManaConversionMod ?? 0.0) + SecondaryPercent;
        return "its Mana Conversion modifier by 2.5%";
    }

    private static string RaiseWarMagic(WorldObject target)
    {
        target.WeaponWarMagicMod = (target.WeaponWarMagicMod ?? 0.0) + SecondaryPercent;
        return "its War Magic modifier by 2.5%";
    }

    private static string RaiseLifeMagic(WorldObject target)
    {
        target.WeaponLifeMagicMod = (target.WeaponLifeMagicMod ?? 0.0) + SecondaryPercent;
        return "its Life Magic modifier by 2.5%";
    }

    /// <summary>
    /// 2.5% of the untinkered Weapon Time, at least 1, off the current Weapon Time (never below 0)
    /// </summary>
    private static string LowerWeaponTime(WorldObject target)
    {
        var baseWeaponTime = target.BaseWeaponTime is > 0 ? target.BaseWeaponTime.Value : target.WeaponTime ?? 0;
        var cut = Math.Max(1, (int)Math.Round(baseWeaponTime * SecondaryPercent));
        var weaponTime = target.WeaponTime ?? baseWeaponTime;
        cut = Math.Min(cut, weaponTime);
        target.WeaponTime = weaponTime - cut;
        return $"lowering its Weapon Time by {cut}";
    }

    /// <summary>
    /// 2.5% of the untinkered Weapon Time, at least 1, onto the current Weapon Time: the pure damage tinkers' cost
    /// </summary>
    private static string RaiseWeaponTime(WorldObject target)
    {
        var baseWeaponTime = target.BaseWeaponTime is > 0 ? target.BaseWeaponTime.Value : target.WeaponTime ?? 0;
        var added = Math.Max(1, (int)Math.Round(baseWeaponTime * SecondaryPercent));
        target.WeaponTime = (target.WeaponTime ?? baseWeaponTime) + added;
        return $"raising its Weapon Time by {added}";
    }

    /// <summary>
    /// A share of an untinkered stat, at least 1
    /// </summary>
    private static int PercentOf(int baseValue, double percent)
    {
        return Math.Max(1, (int)(baseValue * percent));
    }

    private static double Plus(double? value, double amount)
    {
        return (value ?? 0.0) + amount;
    }
}
