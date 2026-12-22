using System.Collections.Generic;
using ACE.Common;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Factories;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

/// <summary>
/// The Phase 5 unique profession crafts: the new kinds of ArmorPatch, ArmorTreatment and WeaponTreatment
/// </summary>
[TestClass]
public class UniqueCraftTests
{
    [TestMethod]
    public void ArmorModifications_HaveTheirEffects()
    {
        var feather = ArmorPatch.GetEffect(ArmorCraftKind.Featherweight, baseArmor: 500, baseWard: 40, armorSlots: 2);
        Assert.AreEqual(0, feather.ArmorLevel);
        Assert.AreEqual(-0.25, feather.BurdenPercent, 1e-9);
        Assert.AreEqual(-0.02, feather.ResourcePenalty, 1e-9);

        var weave = ArmorPatch.GetEffect(ArmorCraftKind.Spellweave, baseArmor: 500, baseWard: 40, armorSlots: 3);
        Assert.AreEqual(0, weave.WardLevel);
        Assert.AreEqual(0.06, weave.ManaCostReduction, 1e-9);

        var boss = ArmorPatch.GetEffect(ArmorCraftKind.ShieldBoss, baseArmor: 400, baseWard: 0, armorSlots: 1);
        Assert.AreEqual(100, boss.ArmorLevel);
        Assert.AreEqual(0, boss.ResourcePenalty, 1e-9);

        var bulwark = ArmorPatch.GetEffect(ArmorCraftKind.Bulwark, baseArmor: 500, baseWard: 0, armorSlots: 2);
        Assert.AreEqual(150, bulwark.ArmorLevel);
        Assert.AreEqual(0.06, bulwark.ResourcePenalty, 1e-9);
        Assert.AreEqual(0.20, bulwark.BurdenPercent, 1e-9);
    }

    [TestMethod]
    public void ArmorCraftKinds_ReadUpToBulwark()
    {
        var patch = CreateItem(WeenieType.ArmorPatch, new Dictionary<PropertyInt, int> { [PropertyInt.ArmorCraftKind] = 7 });
        Assert.AreEqual(ArmorCraftKind.Bulwark, ArmorPatch.GetKind(patch));

        patch.SetProperty(PropertyInt.ArmorCraftKind, 8);
        Assert.AreEqual(ArmorCraftKind.Padding, ArmorPatch.GetKind(patch));
    }

    [TestMethod]
    public void Featherweight_LowersBurden()
    {
        var armor = CreateArmor(200);
        armor.EncumbranceVal = 400;

        ArmorPatch.Apply(armor, ArmorCraftKind.Featherweight, ArmorPatch.GetEffect(ArmorCraftKind.Featherweight, armor));

        Assert.AreEqual(300, armor.EncumbranceVal);
        Assert.AreEqual(200, armor.ArmorLevel);
        Assert.IsTrue(armor.ArmorCraftApplied);
    }

    [TestMethod]
    public void GossamerLining_CoversEveryTypeAtFourPercent()
    {
        var now = Time.GetUnixTime();
        var armor = CreateArmor(100);
        ArmorTreatment.Apply(armor, ArmorTreatmentKind.GossamerLining, now);

        Assert.AreEqual(0.04, ArmorTreatment.GetResistanceBonus(armor, DamageType.Fire, 1.0, 0.10, now), 1e-9);
        Assert.AreEqual(0.04, ArmorTreatment.GetResistanceBonus(armor, DamageType.Slash, 1.0, 0.10, now), 1e-9);
    }

    [TestMethod]
    public void WornCountTreatments_AddNoProtection()
    {
        var now = Time.GetUnixTime();
        var armor = CreateArmor(100);
        ArmorTreatment.Apply(armor, ArmorTreatmentKind.StalkersDubbin, now);

        Assert.AreEqual(0, ArmorTreatment.GetResistanceBonus(armor, DamageType.Slash, 1.0, 0.10, now), 1e-9);
        Assert.AreEqual(ArmorTreatmentKind.StalkersDubbin, ArmorTreatment.GetActiveTreatment(armor, now).Kind);
    }

    [TestMethod]
    public void JewelersPolish_GoesOnJewelryOnly()
    {
        var polish = CreateItem(WeenieType.ArmorTreatment, new Dictionary<PropertyInt, int>());
        var ring = CreateItem(WeenieType.Generic, new Dictionary<PropertyInt, int> { [PropertyInt.ItemType] = (int)ItemType.Jewelry });

        Assert.IsNull(ArmorTreatment.GetTargetError(ArmorTreatmentKind.JewelersPolish, polish, ring));
        Assert.IsNotNull(ArmorTreatment.GetTargetError(ArmorTreatmentKind.JewelersPolish, polish, CreateArmor(100)));
        Assert.IsNotNull(ArmorTreatment.GetTargetError(ArmorTreatmentKind.TemperingCompound, polish, ring));
    }

    [TestMethod]
    public void WeaponCraftKinds_AreSortedIntoSlots()
    {
        Assert.IsTrue(WeaponTreatment.IsModification(WeaponTreatmentKind.CompositeLimbs));
        Assert.IsTrue(WeaponTreatment.IsModification(WeaponTreatmentKind.SpellEtching));
        Assert.IsTrue(WeaponTreatment.IsModification(WeaponTreatmentKind.FocusingLens));
        Assert.IsTrue(WeaponTreatment.IsModification(WeaponTreatmentKind.HonedEdge));
        Assert.IsFalse(WeaponTreatment.IsModification(WeaponTreatmentKind.SerratedEdge));
        Assert.IsTrue(WeaponTreatment.IsOil(WeaponTreatmentKind.VolatileOil));
        Assert.IsTrue(WeaponTreatment.IsOil(WeaponTreatmentKind.SiphonOil));
        Assert.IsFalse(WeaponTreatment.IsOil(WeaponTreatmentKind.RendingStone));
        Assert.IsTrue(WeaponTreatment.IsAmmoCraft(WeaponTreatmentKind.BarbedArrowheads));
        Assert.IsTrue(WeaponTreatment.IsAmmoCraft(WeaponTreatmentKind.FlightFeathers));
    }

    [TestMethod]
    public void NewTreatments_RecordTheirKind_AndDontActAsStones()
    {
        var sword = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Slash);
        var now = Time.GetUnixTime();

        WeaponTreatment.Apply(sword, WeaponTreatmentKind.SerratedEdge, now);

        Assert.AreEqual(WeaponTreatmentKind.SerratedEdge, WeaponTreatment.GetActiveTreatment(sword, now).Kind);
        Assert.AreEqual(1.0f, WeaponTreatment.GetPhysicalDamageMod(sword), 1e-6);
        Assert.AreEqual(WeaponTreatment.CraftBleedChance, WeaponTreatment.GetBleedChance(sword), 1e-9);

        WeaponTreatment.Apply(sword, WeaponTreatmentKind.RendingStone, now);
        Assert.AreEqual(0.0, WeaponTreatment.GetBleedChance(sword), 1e-9);
        Assert.AreEqual(WeaponTreatment.RendingArmorPenetration, WeaponTreatment.GetArmorPenetration(sword), 1e-6);

        WeaponTreatment.Apply(sword, WeaponTreatmentKind.SharpeningStone, now);
        Assert.AreEqual(WeaponTreatment.TreatmentDamageMod, WeaponTreatment.GetPhysicalDamageMod(sword), 1e-6);
        Assert.AreEqual(0.0f, WeaponTreatment.GetArmorPenetration(sword), 1e-6);
    }

    [TestMethod]
    public void OldStones_WithoutARecordedKind_StillCount()
    {
        var mace = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Bludgeon);
        var now = Time.GetUnixTime();
        mace.SetProperty(PropertyFloat.WeaponStoneExpiration, now + 600);

        Assert.AreEqual(WeaponTreatmentKind.WeightStone, WeaponTreatment.GetActiveTreatment(mace, now).Kind);
        Assert.AreEqual(WeaponTreatment.TreatmentDamageMod, WeaponTreatment.GetPhysicalDamageMod(mace), 1e-6);
    }

    [TestMethod]
    public void CompositeLimbs_HitHarderAndSlower()
    {
        var bow = CreateWeapon(WeenieType.MissileLauncher, DamageType.Pierce);
        WeaponTreatment.Apply(bow, WeaponTreatmentKind.CompositeLimbs, Time.GetUnixTime());

        Assert.AreEqual(WeaponTreatment.CompositeDamageMod, WeaponTreatment.GetPhysicalDamageMod(bow), 1e-6);
        Assert.AreEqual(WeaponTreatment.CompositeSpeedMod, WeaponTreatment.GetAttackSpeedMod(bow), 1e-6);
        Assert.IsNotNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.CompositeLimbs, CreateWeapon(WeenieType.MeleeWeapon, DamageType.Slash)));
    }

    [TestMethod]
    public void AmmoCrafts_SetTheAmmoEffect()
    {
        var arrows = CreateItem(
            WeenieType.Ammunition,
            new Dictionary<PropertyInt, int> { [PropertyInt.AmmoType] = (int)AmmoType.Arrow }
        );

        Assert.IsNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.BarbedArrowheads, arrows));
        Assert.IsNotNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.BarbedArrowheads, CreateWeapon(WeenieType.MissileLauncher, DamageType.Pierce)));

        WeaponTreatment.Apply(arrows, WeaponTreatmentKind.BarbedArrowheads, Time.GetUnixTime());

        Assert.AreEqual((int)AmmoEffect.Barbed, arrows.GetProperty(PropertyInt.AmmoEffect));
        Assert.AreEqual(1000, arrows.GetProperty(PropertyInt.AmmoEffectUsesRemaining));
    }

    [TestMethod]
    public void TwinSetting_AddsASocket_Once()
    {
        var armor = CreateArmor(100);
        var limit = LootGenerationFactory.ItemSocketLimit(armor);

        Assert.IsNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.TwinSetting, armor));

        WeaponTreatment.Apply(armor, WeaponTreatmentKind.TwinSetting, Time.GetUnixTime());

        Assert.AreEqual(limit + 1, LootGenerationFactory.ItemSocketLimit(armor));
        Assert.IsNotNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.TwinSetting, armor));
        Assert.IsNull(WeaponTreatment.GetActiveTreatment(armor).Kind);
    }

    [TestMethod]
    public void HonedEdge_IsPermanent_AndLeavesRoomForATreatment()
    {
        var sword = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Slash);
        var now = Time.GetUnixTime();

        WeaponTreatment.Apply(sword, WeaponTreatmentKind.HonedEdge, now);
        WeaponTreatment.Apply(sword, WeaponTreatmentKind.SerratedEdge, now);

        Assert.AreEqual(WeaponTreatment.HonedCritChance, WeaponTreatment.GetCritChanceBonus(sword), 1e-6);
        Assert.AreEqual(WeaponTreatment.CraftBleedChance, WeaponTreatment.GetBleedChance(sword), 1e-9);

        WeaponTreatment.Apply(sword, WeaponTreatmentKind.BalancedGrip, now);
        Assert.AreEqual(0.0f, WeaponTreatment.GetCritChanceBonus(sword), 1e-6);
    }

    [TestMethod]
    public void TwinSetting_TakesTheModificationSlot()
    {
        var now = Time.GetUnixTime();
        var sword = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Slash);
        WeaponTreatment.Apply(sword, WeaponTreatmentKind.BalancedGrip, now);

        // it asks before replacing a Grip, and then nothing replaces it
        Assert.IsNotNull(WeaponTreatment.GetConfirmQuestion(WeaponTreatmentKind.TwinSetting, sword, sword, now));
        WeaponTreatment.Apply(sword, WeaponTreatmentKind.TwinSetting, now);

        Assert.IsNull(WeaponTreatment.GetModification(sword));
        Assert.IsNotNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.WeightedGrip, sword));
        Assert.IsNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.SharpeningStone, sword));

        // armor that's been padded can't take one
        var armor = CreateArmor(100);
        ArmorPatch.Apply(armor, ArmorCraftKind.Padding, ArmorPatch.GetEffect(ArmorCraftKind.Padding, armor));
        Assert.IsNotNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.TwinSetting, armor));
    }

    [TestMethod]
    public void BleedTicksLeft_CountsDownFromFour()
    {
        Assert.AreEqual(4, DamageEvent.GetBleedTicksLeft(20, 0, 5));
        Assert.AreEqual(3, DamageEvent.GetBleedTicksLeft(20, -5, 5));
        Assert.AreEqual(1, DamageEvent.GetBleedTicksLeft(20, -15, 5));
        Assert.AreEqual(0, DamageEvent.GetBleedTicksLeft(20, -20, 5));
    }

    [TestMethod]
    public void FocusingLens_AndSpellEtching_AreCasterMods()
    {
        var wand = CreateItem(WeenieType.Caster, new Dictionary<PropertyInt, int>());
        WeaponTreatment.Apply(wand, WeaponTreatmentKind.FocusingLens, Time.GetUnixTime());

        Assert.AreEqual(WeaponTreatment.FocusingLensCritChance, WeaponTreatment.GetSpellCritChanceBonus(wand), 1e-6);
        Assert.AreEqual(1.0f, WeaponTreatment.GetManaCostMod(wand), 1e-6);

        WeaponTreatment.Apply(wand, WeaponTreatmentKind.SpellEtching, Time.GetUnixTime());
        Assert.AreEqual(0.0f, WeaponTreatment.GetSpellCritChanceBonus(wand), 1e-6);
        Assert.AreEqual(WeaponTreatment.EtchingProcChanceMod, WeaponTreatment.GetProcChanceMod(wand), 1e-6);
    }

    private static WorldObject CreateArmor(int armorLevel)
    {
        return CreateItem(
            WeenieType.Clothing,
            new Dictionary<PropertyInt, int> { [PropertyInt.ItemType] = (int)ItemType.Armor, [PropertyInt.ArmorLevel] = armorLevel }
        );
    }

    private static WorldObject CreateWeapon(WeenieType weenieType, DamageType damageType)
    {
        return CreateItem(weenieType, new Dictionary<PropertyInt, int> { [PropertyInt.DamageType] = (int)damageType });
    }

    private static WorldObject CreateItem(WeenieType weenieType, Dictionary<PropertyInt, int> ints)
    {
        var weenie = new Weenie
        {
            WeenieClassId = 999998,
            ClassName = "uniquecrafttest",
            WeenieType = weenieType,
            PropertiesInt = ints,
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "Test Item" },
        };

        return new GenericObject(weenie, new ObjectGuid(0x80000002));
    }
}
