using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Network.Structure;
using ACE.Server.WorldObjects.Managers;

namespace ACE.Server.WorldObjects;

public class Creature_BodyPart
{
    public Creature Creature;
    public KeyValuePair<CombatBodyPart, PropertiesBodyPart> Biota;

    public EnchantmentManager EnchantmentManager => Creature.EnchantmentManager;

    public Creature_BodyPart(Creature creature, KeyValuePair<CombatBodyPart, PropertiesBodyPart> biota)
    {
        Creature = creature;
        Biota = biota;
    }

    /// <summary>
    /// Main entry point for getting the armor mod
    /// </summary>
    /// <param name="armorPenetration">The attacker's Armor Cleaving + Armor Rending + spec bonus (see ArmorPenetration)</param>
    public float GetArmorMod(
        DamageType damageType,
        List<WorldObject> armorLayers,
        Creature attacker,
        WorldObject weapon,
        float armorPenetration = 0.0f
    )
    {
        var effectiveArmorVsType = GetEffectiveArmorVsType(damageType, armorLayers, attacker, weapon);

        if (attacker is Player)
        {
            effectiveArmorVsType *= LevelScaling.GetMonsterArmorWardScalar(attacker, Creature);
        }
        else
        {
            effectiveArmorVsType *= LevelScaling.GetPlayerArmorWardScalar(Creature, attacker);
        }

        if (armorPenetration > 0 && effectiveArmorVsType > 0)
        {
            effectiveArmorVsType *= ArmorPenetration.GetArmorRemaining(
                armorPenetration,
                GetBaseArmorVsType(damageType, armorLayers),
                ArmorPenetration.GetReferenceArmor(Creature),
                effectiveArmorVsType
            );
        }

        return SkillFormula.CalcArmorMod(effectiveArmorVsType);
    }

    /// <summary>
    /// The body part's armor before buffs and debuffs (imperil, impen, banes), which armor penetration scales with
    /// </summary>
    public float GetBaseArmorVsType(DamageType damageType, List<WorldObject> armorLayers)
    {
        // For monsters, we don't use the armorMod float (see GetEffectiveArmorVsType)
        var armorMod = Creature.IsMonster ? 1.0f : (float)Creature.GetArmorVsType(damageType);

        var baseArmor = Biota.Value.BaseArmor * armorMod;

        if (Creature is { IsMonster: true, CreatureArmorEffectsDamageReduction: true })
        {
            var worn = 0.0f;
            foreach (var armorLayer in armorLayers)
            {
                worn += GetArmorMod(armorLayer, damageType, ignoreMagicArmor: true);
            }

            baseArmor = Creature.ArmorTakesHigher ? Math.Max(baseArmor, worn) : baseArmor + worn;
        }

        return baseArmor;
    }

    public float GetEffectiveArmorVsType(
        DamageType damageType,
        List<WorldObject> armorLayers,
        Creature attacker,
        WorldObject weapon
    )
    {
        var ignoreMagicArmor = (weapon?.IgnoreMagicArmor ?? false) || (attacker?.IgnoreMagicArmor ?? false);
        var ignoreMagicResist = (weapon?.IgnoreMagicResist ?? false) || (attacker?.IgnoreMagicResist ?? false);

        // get base AL / RL
        var armorMod = (float)Creature.GetArmorVsType(damageType);

        if (Creature.IsMonster) // For monsters, we don't use the armorMod float. We simply adjust BaseArmorLevel, WardLevel, and Resist types as needed
        {
            armorMod = 1.0f;
        }

        var armorVsType = Biota.Value.BaseArmor * armorMod;

        // additive enchantments:
        // imperil / armor
        var enchantmentMod = ignoreMagicResist ? 0 : EnchantmentManager.GetBodyArmorMod();
        var enchantmentMultiplicativeMod = ignoreMagicResist ? 0 : EnchantmentManager.GetBodyArmorMultiplicativeMod();

        var effectiveAL = (armorVsType + enchantmentMod) * enchantmentMultiplicativeMod;

        // handle monsters w/ multiple layers of armor
        if (Creature is {IsMonster: true, CreatureArmorEffectsDamageReduction: true})
        {
            var worn = 0.0f;
            foreach (var armorLayer in armorLayers)
            {
                worn += GetArmorMod(armorLayer, damageType, ignoreMagicArmor);
            }

            effectiveAL = Creature.ArmorTakesHigher ? Math.Max(effectiveAL, worn) : effectiveAL + worn;
        }

        return effectiveAL;
    }

    /// <summary>
    /// Returns the effective AL for 1 piece of armor/clothing
    /// </summary>
    /// <param name="armor">A piece of armor or clothing</param>
    public float GetArmorMod(WorldObject armor, DamageType damageType, bool ignoreMagicArmor)
    {
        // get base armor/resistance level
        var baseArmor = armor.GetProperty(PropertyInt.ArmorLevel) ?? 0;
        var armorType = armor.GetProperty(PropertyInt.ArmorType) ?? 0;
        var resistance = Creature.GetResistance(armor, damageType);

        /*Console.WriteLine(armor.Name);
        Console.WriteLine("--");
        Console.WriteLine("Base AL: " + baseArmor);
        Console.WriteLine("Base RL: " + resistance);*/

        // armor level additives
        var armorMod = ignoreMagicArmor ? 0 : armor.EnchantmentManager.GetArmorMod();
        // Console.WriteLine("Impen: " + armorMod);
        var effectiveAL = baseArmor + armorMod;

        // resistance additives
        var armorBane = ignoreMagicArmor ? 0 : armor.EnchantmentManager.GetArmorModVsType(damageType);
        // Console.WriteLine("Bane: " + armorBane);
        var effectiveRL = (float)(resistance + armorBane);

        // an armor treatment (Tempering Compound, Hide Dubbin, Fur Lining) raises the piece's own protection
        effectiveRL += (float)ArmorTreatment.GetResistanceBonus(armor, damageType, resistance);

        // Worker Venom and Frigid Shard, up to their cap
        effectiveRL += (float)Infusion.GetProtectionBonus(armor, damageType, effectiveRL);


        // jewelrating: direct below 1.0, diminishing returns above 1.0, hard cap at 1.5
        var jewelBaneRating = ArmorProfile.GetJewelBaneRating(armor, damageType);
        var directPortion = Math.Clamp(1.0f - effectiveRL, 0.0f, jewelBaneRating);
        var excessPortion = jewelBaneRating - directPortion;
        var postDirect = effectiveRL + directPortion;
        effectiveRL = Math.Min(postDirect + excessPortion * (1.5f - postDirect), 1.5f);

        // resistance clamp
        effectiveRL = Math.Clamp(effectiveRL, -2.0f, 2.0f);

        // TODO: could brittlemail / lures send a piece of armor or clothing's AL into the negatives?
        //if (effectiveAL < 0 && effectiveRL != 0)
        //effectiveRL = 1.0f / effectiveRL;

        /*Console.WriteLine("Effective AL: " + effectiveAL);
        Console.WriteLine("Effective RL: " + effectiveRL);
        Console.WriteLine();*/

        return effectiveAL * effectiveRL;
    }

    public List<WorldObject> GetArmorLayers(CombatBodyPart bodyPart)
    {
        var coverageMask = BodyParts.GetCoverageMask(bodyPart);

        var equipped = Creature
            .EquippedObjects.Values.Where(e => e is Clothing && (e.ClothingPriority & coverageMask) != 0)
            .ToList();

        return equipped;
    }
}
