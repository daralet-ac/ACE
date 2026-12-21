using System.Collections.Generic;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

/// <summary>
/// The 2026-12-19 tinker rework (TinkerEffects): every weapon, launcher, caster and armor salvage gives its kind's main
/// bonus and one secondary
/// </summary>
[TestClass]
public class TinkerEffectsTests
{
    [TestMethod]
    public void WeaponMetals_AddFivePercentDamage_AndTheirSecondary()
    {
        var iron = CreateWeapon();
        TinkerEffects.TinkerWeapon(iron, MaterialType.Iron);
        Assert.AreEqual(107, iron.Damage, "Iron is the pure one: 7.5%");
        Assert.AreEqual(41, iron.WeaponTime, "and 2.5% slower, at least 1");
        Assert.IsNull(iron.WeaponOffense);

        var copper = CreateWeapon();
        TinkerEffects.TinkerWeapon(copper, MaterialType.Copper);
        Assert.AreEqual(105, copper.Damage);
        Assert.AreEqual(1.025, copper.WeaponOffense.Value, 1e-9);

        var brass = CreateWeapon();
        TinkerEffects.TinkerWeapon(brass, MaterialType.Brass);
        Assert.AreEqual(1.025, brass.WeaponPhysicalDefense.Value, 1e-9);

        var silver = CreateWeapon();
        TinkerEffects.TinkerWeapon(silver, MaterialType.Silver);
        Assert.AreEqual(1.025, silver.WeaponMagicalDefense.Value, 1e-9);

        var pyreal = CreateWeapon();
        TinkerEffects.TinkerWeapon(pyreal, MaterialType.Pyreal);
        Assert.AreEqual(105, pyreal.Damage);
        Assert.AreEqual(39, pyreal.WeaponTime, "2.5% of 40, rounded, is 1");
    }

    [TestMethod]
    public void WeaponTime_NeverGoesBelowZero()
    {
        var weapon = CreateWeapon();
        weapon.BaseWeaponTime = 0;
        weapon.WeaponTime = 0;

        TinkerEffects.TinkerWeapon(weapon, MaterialType.Pyreal);

        Assert.AreEqual(0, weapon.WeaponTime);
    }

    [TestMethod]
    public void Woods_AddFivePercentDamageMod_MahoganySevenAndAHalf()
    {
        var pine = CreateLauncher();
        TinkerEffects.TinkerLauncher(pine, MaterialType.Pine);
        Assert.AreEqual(2.0 + 0.05 * 2.0, pine.DamageMod.Value, 1e-9);
        Assert.AreEqual(1.025, pine.WeaponOffense.Value, 1e-9);

        var oak = CreateLauncher();
        TinkerEffects.TinkerLauncher(oak, MaterialType.Oak);
        Assert.AreEqual(39, oak.WeaponTime);

        var teak = CreateLauncher();
        TinkerEffects.TinkerLauncher(teak, MaterialType.Teak);
        Assert.AreEqual(1.025, teak.WeaponPhysicalDefense.Value, 1e-9);

        var ebony = CreateLauncher();
        TinkerEffects.TinkerLauncher(ebony, MaterialType.Ebony);
        Assert.AreEqual(1.025, ebony.WeaponMagicalDefense.Value, 1e-9);

        var mahogany = CreateLauncher();
        TinkerEffects.TinkerLauncher(mahogany, MaterialType.Mahogany);
        Assert.AreEqual(2.0 + 0.075 * 2.0, mahogany.DamageMod.Value, 1e-9);
        Assert.IsNull(mahogany.WeaponOffense);
        Assert.AreEqual(41, mahogany.WeaponTime);
    }

    [TestMethod]
    public void CasterGems_RaiseTheModsTheCasterHas()
    {
        var war = CreateCaster(elemental: true, restoration: false);
        Assert.IsTrue(TinkerEffects.CanTinkerCaster(war, MaterialType.GreenGarnet));
        Assert.IsTrue(TinkerEffects.CanTinkerCaster(war, MaterialType.LavenderJade));
        Assert.IsFalse(TinkerEffects.CanTinkerCaster(war, MaterialType.RoseQuartz));
        Assert.IsFalse(TinkerEffects.CanTinkerCaster(CreateCaster(elemental: false, restoration: false), MaterialType.Opal));

        TinkerEffects.TinkerCaster(war, MaterialType.Opal);
        Assert.AreEqual(1.5 + 0.05 * 1.5, war.ElementalDamageMod.Value, 1e-9);
        Assert.AreEqual(0.025, war.ManaConversionMod.Value, 1e-9);
        Assert.IsNull(war.WeaponRestorationSpellsMod);

        var life = CreateCaster(elemental: false, restoration: true);
        TinkerEffects.TinkerCaster(life, MaterialType.Malachite);
        Assert.AreEqual(1.2 + 0.05 * 1.2, life.WeaponRestorationSpellsMod.Value, 1e-9);
        Assert.AreEqual(1.025, life.WeaponPhysicalDefense.Value, 1e-9);

        var both = CreateCaster(elemental: true, restoration: true);
        TinkerEffects.TinkerCaster(both, MaterialType.GreenGarnet);
        Assert.AreEqual(1.5 + 0.05 * 1.5, both.ElementalDamageMod.Value, 1e-9);
        Assert.AreEqual(1.2 + 0.05 * 1.2, both.WeaponRestorationSpellsMod.Value, 1e-9);
        Assert.AreEqual(0.025, both.WeaponWarMagicMod.Value, 1e-9);
        Assert.IsNull(both.WeaponLifeMagicMod);

        TinkerEffects.TinkerCaster(both, MaterialType.LavenderJade);
        Assert.AreEqual(0.025, both.WeaponLifeMagicMod.Value, 1e-9);
    }

    [TestMethod]
    public void ArmorSalvage_AddsArmorAndWard_AndItsSecondary()
    {
        var steel = CreateArmor(ArmorWeightClass.Heavy);
        TinkerEffects.TinkerArmor(steel, MaterialType.Steel, 2);
        Assert.AreEqual(215, steel.ArmorLevel, "7.5% of 200");
        Assert.AreEqual(107, steel.WardLevel, "7.5% of 100");
        Assert.AreEqual(0.01, steel.ArmorResourcePenalty.Value, 1e-9, "0.5% per slot");
        Assert.IsNull(steel.ArmorAttackMod);

        var bronze = CreateArmor(ArmorWeightClass.Heavy);
        TinkerEffects.TinkerArmor(bronze, MaterialType.Bronze, 2);
        Assert.AreEqual(210, bronze.ArmorLevel);
        Assert.AreEqual(105, bronze.WardLevel);
        Assert.IsNull(bronze.ArmorResourcePenalty);
        Assert.AreEqual(0.0025, bronze.ArmorAttackMod.Value, 1e-9);
        Assert.AreEqual(0.0025, bronze.ArmorTwohandedCombatMod.Value, 1e-9);
        Assert.IsNull(bronze.ArmorShieldMod);

        var brass = CreateArmor(ArmorWeightClass.Heavy);
        TinkerEffects.TinkerArmor(brass, MaterialType.Brass, 2);
        Assert.AreEqual(0.0025, brass.ArmorPhysicalDefMod.Value, 1e-9);
        Assert.AreEqual(0.0025, brass.ArmorMagicDefMod.Value, 1e-9);
        Assert.IsNull(brass.ArmorHealthRegenMod);

        var silver = CreateArmor(ArmorWeightClass.Heavy);
        TinkerEffects.TinkerArmor(silver, MaterialType.Silver, 2);
        Assert.AreEqual(0.0025, silver.ArmorDeceptionMod.Value, 1e-9);
        Assert.AreEqual(0.0025, silver.ArmorHealthRegenMod.Value, 1e-9);
        Assert.IsNull(silver.ArmorMagicDefMod);

        var gold = CreateArmor(ArmorWeightClass.Heavy);
        TinkerEffects.TinkerArmor(gold, MaterialType.Gold, 2);
        Assert.AreEqual(0.0025, gold.ArmorPerceptionMod.Value, 1e-9);
        Assert.AreEqual(0.0025, gold.ArmorHealthRegenMod.Value, 1e-9);

        var reedshark = CreateArmor(ArmorWeightClass.Light);
        TinkerEffects.TinkerArmor(reedshark, MaterialType.ReedSharkHide, 2);
        Assert.AreEqual(0.005, reedshark.ArmorRunMod.Value, 1e-9);
        Assert.IsNull(reedshark.ArmorPerceptionMod);
        Assert.IsNull(reedshark.ArmorStaminaRegenMod);

        var mattekar = CreateArmor(ArmorWeightClass.Light);
        TinkerEffects.TinkerArmor(mattekar, MaterialType.MattekarHide, 2);
        Assert.AreEqual(0.0025, mattekar.ArmorPerceptionMod.Value, 1e-9);
        Assert.AreEqual(0.0025, mattekar.ArmorStaminaRegenMod.Value, 1e-9);

        var gromnie = CreateArmor(ArmorWeightClass.Light);
        TinkerEffects.TinkerArmor(gromnie, MaterialType.GromnieHide, 2);
        Assert.AreEqual(0.0025, gromnie.ArmorDeceptionMod.Value, 1e-9);
        Assert.AreEqual(0.0025, gromnie.ArmorStaminaRegenMod.Value, 1e-9);

        var velvet = CreateArmor(ArmorWeightClass.Cloth);
        TinkerEffects.TinkerArmor(velvet, MaterialType.Velvet, 1);
        Assert.AreEqual(0.00125, velvet.ArmorWarMagicMod.Value, 1e-9);
        Assert.AreEqual(0.00125, velvet.ManaConversionMod.Value, 1e-9);
        Assert.IsNull(velvet.ArmorShieldMod);

        var silk = CreateArmor(ArmorWeightClass.Cloth);
        TinkerEffects.TinkerArmor(silk, MaterialType.Silk, 2);
        Assert.AreEqual(0.0025, silk.ArmorLifeMagicMod.Value, 1e-9);
        Assert.AreEqual(0.0025, silk.ManaConversionMod.Value, 1e-9);

        var wool = CreateArmor(ArmorWeightClass.Cloth);
        TinkerEffects.TinkerArmor(wool, MaterialType.Wool, 2);
        Assert.AreEqual(0.0025, wool.ArmorPerceptionMod.Value, 1e-9);
        Assert.AreEqual(0.0025, wool.ArmorManaRegenMod.Value, 1e-9);

        var satin = CreateArmor(ArmorWeightClass.Cloth);
        TinkerEffects.TinkerArmor(satin, MaterialType.Satin, 2);
        Assert.AreEqual(0.0025, satin.ArmorDeceptionMod.Value, 1e-9);
        Assert.AreEqual(0.0025, satin.ArmorManaRegenMod.Value, 1e-9);
    }

    [TestMethod]
    public void OffenseTinkers_RaiseShield_OnShieldItems()
    {
        var heavy = CreateArmor(ArmorWeightClass.Heavy);
        heavy.ArmorShieldMod = 0.01;
        TinkerEffects.TinkerArmor(heavy, MaterialType.Bronze, 2);
        Assert.AreEqual(0.0125, heavy.ArmorShieldMod.Value, 1e-9);
        Assert.IsNull(heavy.ArmorTwohandedCombatMod);
        Assert.AreEqual(0.0025, heavy.ArmorAttackMod.Value, 1e-9);

        var light = CreateArmor(ArmorWeightClass.Light);
        light.ArmorShieldMod = 0.0;
        TinkerEffects.TinkerArmor(light, MaterialType.ArmoredilloHide, 2);
        Assert.AreEqual(0.0025, light.ArmorDualWieldMod.Value, 1e-9, "a zero Shield modifier does not count");

        var shield = CreateArmor(ArmorWeightClass.Light);
        shield.CombatUse = CombatUse.Shield;
        TinkerEffects.TinkerArmor(shield, MaterialType.ArmoredilloHide, 2);
        Assert.AreEqual(0.0025, shield.ArmorShieldMod.Value, 1e-9);
        Assert.IsNull(shield.ArmorDualWieldMod);
    }

    [TestMethod]
    public void PureArmorTinker_AddsToExistingPenalty()
    {
        var armor = CreateArmor(ArmorWeightClass.Cloth);
        armor.ArmorResourcePenalty = -0.02;
        TinkerEffects.TinkerArmor(armor, MaterialType.Linen, 4);
        Assert.AreEqual(0.0, armor.ArmorResourcePenalty.Value, 1e-9);
    }

    [TestMethod]
    public void ArmorWithoutWard_GetsOnlyArmor()
    {
        var armor = CreateArmor(ArmorWeightClass.Light);
        armor.WardLevel = null;
        armor.BaseWard = null;

        TinkerEffects.TinkerArmor(armor, MaterialType.Leather, 1);

        Assert.AreEqual(215, armor.ArmorLevel);
        Assert.IsNull(armor.WardLevel);
    }

    [TestMethod]
    public void EachSalvage_HasOneKind()
    {
        Assert.IsTrue(TinkerEffects.IsWeaponMetal(MaterialType.Pyreal));
        Assert.IsFalse(TinkerEffects.IsWeaponMetal(MaterialType.Steel));
        Assert.IsTrue(TinkerEffects.IsArmorMetal(MaterialType.Gold));
        Assert.IsTrue(TinkerEffects.IsArmorSalvage(MaterialType.Satin));
        Assert.IsFalse(TinkerEffects.IsArmorSalvage(MaterialType.Iron));
        Assert.IsTrue(TinkerEffects.IsWood(MaterialType.Oak));
        Assert.IsTrue(TinkerEffects.IsCasterGem(MaterialType.GreenGarnet));
        Assert.IsFalse(TinkerEffects.IsCasterGem(MaterialType.RoseQuartz));
    }

    [TestMethod]
    public void CheckTinkerType_SendsEachSalvageToItsItems()
    {
        var heavy = CreateArmor(ArmorWeightClass.Heavy);
        var light = CreateArmor(ArmorWeightClass.Light);
        var cloth = CreateArmor(ArmorWeightClass.Cloth);
        var weapon = CreateWeapon();

        Assert.IsTrue(Check(MaterialType.Steel, heavy));
        Assert.IsFalse(Check(MaterialType.Steel, weapon));
        Assert.IsTrue(Check(MaterialType.Iron, weapon));
        Assert.IsFalse(Check(MaterialType.Iron, heavy));
        Assert.IsTrue(Check(MaterialType.Copper, weapon));
        Assert.IsFalse(Check(MaterialType.Copper, heavy));

        // Brass and Silver: Weaponsmithing on weapons, Armorsmithing on Heavy armor, nothing on Light
        Assert.AreEqual(Skill.Armorsmithing, TinkerEffects.SkillFor(Skill.Weaponsmithing, MaterialType.Brass, heavy));
        Assert.AreEqual(Skill.Weaponsmithing, TinkerEffects.SkillFor(Skill.Weaponsmithing, MaterialType.Brass, weapon));
        Assert.AreEqual(Skill.Weaponsmithing, TinkerEffects.SkillFor(Skill.Weaponsmithing, MaterialType.Iron, heavy));
        Assert.IsTrue(Check(MaterialType.Silver, heavy, Skill.Armorsmithing));
        Assert.IsTrue(Check(MaterialType.Silver, weapon));
        Assert.IsFalse(Check(MaterialType.Silver, light, TinkerEffects.SkillFor(Skill.Weaponsmithing, MaterialType.Silver, light)));
        Assert.IsTrue(TinkerEffects.TinkersAsArmor(MaterialType.Brass, heavy));
        Assert.IsFalse(TinkerEffects.TinkersAsArmor(MaterialType.Brass, weapon));
        Assert.IsTrue(TinkerEffects.TinkersAsArmor(MaterialType.Gold, weapon));
        Assert.IsTrue(Check(MaterialType.GromnieHide, light));
        Assert.IsFalse(Check(MaterialType.GromnieHide, heavy));

        // Linen no longer needs a Resource Penalty to reduce
        Assert.IsTrue(Check(MaterialType.Linen, cloth));

        // armor imbues still go on armor of the imbuing skill's weight class
        Assert.IsTrue(Check(MaterialType.Sunstone, heavy, Skill.Armorsmithing));
        Assert.IsTrue(Check(MaterialType.BlackOpal, light, Skill.Leatherworking));
        Assert.IsTrue(Check(MaterialType.FireOpal, cloth, Skill.Weaving));
        Assert.IsTrue(Check(MaterialType.Sunstone, weapon, Skill.Weaponsmithing));
    }

    private static bool Check(MaterialType material, WorldObject target, Skill? skill = null)
    {
        var source = Create(WeenieType.Salvage, ItemType.Misc);
        source.MaterialType = material;

        return Salvage.CheckTinkerType(null, source, target, skill ?? Salvage.TinkeringTarget[material]);
    }

    private static WorldObject CreateWeapon()
    {
        var item = Create(WeenieType.MeleeWeapon, ItemType.MeleeWeapon);
        item.BaseDamage = 100;
        item.Damage = 100;
        item.BaseWeaponTime = 40;
        item.WeaponTime = 40;
        return item;
    }

    private static WorldObject CreateLauncher()
    {
        var item = Create(WeenieType.MissileLauncher, ItemType.MissileWeapon);
        item.BaseDamageMod = 2.0;
        item.DamageMod = 2.0;
        item.BaseWeaponTime = 40;
        item.WeaponTime = 40;
        return item;
    }

    private static WorldObject CreateCaster(bool elemental, bool restoration)
    {
        var item = Create(WeenieType.Caster, ItemType.Caster);

        if (elemental)
        {
            item.BaseElementalDamageMod = 1.5;
            item.ElementalDamageMod = 1.5;
        }

        if (restoration)
        {
            item.BaseWeaponRestorationSpellsMod = 1.2;
            item.WeaponRestorationSpellsMod = 1.2;
        }

        return item;
    }

    private static WorldObject CreateArmor(ArmorWeightClass weightClass)
    {
        var item = Create(WeenieType.Clothing, ItemType.Armor);
        item.ArmorWeightClass = (int)weightClass;
        item.BaseArmor = 200;
        item.ArmorLevel = 200;
        item.BaseWard = 100;
        item.WardLevel = 100;
        return item;
    }

    private static WorldObject Create(WeenieType weenieType, ItemType itemType)
    {
        var weenie = new Weenie
        {
            WeenieClassId = 999997,
            ClassName = "tinkereffectstest",
            WeenieType = weenieType,
            PropertiesInt = new Dictionary<PropertyInt, int> { [PropertyInt.ItemType] = (int)itemType },
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "Test Item" },
        };

        return new GenericObject(weenie, new ObjectGuid(0x80000003));
    }
}
