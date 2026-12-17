using System.Collections.Generic;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

/// <summary>
/// The hourly armor treatments: Tempering Compound, Hide Dubbin and Fur Lining (ArmorTreatment)
/// </summary>
[TestClass]
public class ArmorTreatmentTests
{
    private const double Now = 1_000_000.0;

    [TestMethod]
    public void EachTreatment_CoversItsDamageTypes()
    {
        Assert.AreEqual(
            DamageType.Slash | DamageType.Pierce | DamageType.Bludgeon,
            ArmorTreatment.GetDamageTypes(ArmorTreatmentKind.TemperingCompound)
        );
        Assert.AreEqual(DamageType.Acid | DamageType.Cold, ArmorTreatment.GetDamageTypes(ArmorTreatmentKind.HideDubbin));
        Assert.AreEqual(DamageType.Fire | DamageType.Electric, ArmorTreatment.GetDamageTypes(ArmorTreatmentKind.FurLining));
    }

    [TestMethod]
    public void Treatment_LastsAnHour()
    {
        var armor = CreateArmor(100);

        Assert.IsNull(ArmorTreatment.GetActiveTreatment(armor, Now).Kind);

        ArmorTreatment.Apply(armor, ArmorTreatmentKind.HideDubbin, Now);

        Assert.AreEqual(ArmorTreatmentKind.HideDubbin, ArmorTreatment.GetActiveTreatment(armor, Now).Kind);
        Assert.AreEqual(3600, ArmorTreatment.GetActiveTreatment(armor, Now).SecondsLeft, 1e-9);
        Assert.AreEqual(ArmorTreatmentKind.HideDubbin, ArmorTreatment.GetActiveTreatment(armor, Now + 3599).Kind);
        Assert.IsNull(ArmorTreatment.GetActiveTreatment(armor, Now + 3600).Kind);
    }

    [TestMethod]
    public void Bonus_IsAShareOfThePiecesOwnProtection_OnlyForItsTypes()
    {
        var armor = CreateArmor(100);
        ArmorTreatment.Apply(armor, ArmorTreatmentKind.TemperingCompound, Now);

        Assert.AreEqual(0.12, ArmorTreatment.GetResistanceBonus(armor, DamageType.Slash, 1.2, 0.10, Now), 1e-9);
        Assert.AreEqual(0.08, ArmorTreatment.GetResistanceBonus(armor, DamageType.Bludgeon, 0.8, 0.10, Now), 1e-9);
        Assert.AreEqual(0, ArmorTreatment.GetResistanceBonus(armor, DamageType.Fire, 1.0, 0.10, Now));

        // nothing to raise on a piece with no protection against the type
        Assert.AreEqual(0, ArmorTreatment.GetResistanceBonus(armor, DamageType.Pierce, 0, 0.10, Now));

        // and nothing once it wears off
        Assert.AreEqual(0, ArmorTreatment.GetResistanceBonus(armor, DamageType.Slash, 1.2, 0.10, Now + 3600));
    }

    [TestMethod]
    public void OneTreatmentPerPiece_AnotherReplacesIt()
    {
        var armor = CreateArmor(100);

        ArmorTreatment.Apply(armor, ArmorTreatmentKind.TemperingCompound, Now);
        ArmorTreatment.Apply(armor, ArmorTreatmentKind.FurLining, Now + 10);

        Assert.AreEqual(ArmorTreatmentKind.FurLining, ArmorTreatment.GetActiveTreatment(armor, Now + 10).Kind);
        Assert.IsFalse(ArmorTreatment.Covers(armor, DamageType.Slash, Now + 10));
        Assert.IsTrue(ArmorTreatment.Covers(armor, DamageType.Electric, Now + 10));
    }

    [TestMethod]
    public void ConfirmQuestion_OnlyWhenSomethingIsReplacedOrRefreshed()
    {
        var armor = CreateArmor(100);
        var compound = CreateTreatment(ArmorTreatmentKind.TemperingCompound, 270);

        Assert.IsNull(ArmorTreatment.GetConfirmQuestion(ArmorTreatmentKind.TemperingCompound, compound, armor, Now));

        ArmorTreatment.Apply(armor, ArmorTreatmentKind.TemperingCompound, Now);
        StringAssert.Contains(ArmorTreatment.GetConfirmQuestion(ArmorTreatmentKind.TemperingCompound, compound, armor, Now), "starts its hour again");
        StringAssert.Contains(ArmorTreatment.GetConfirmQuestion(ArmorTreatmentKind.HideDubbin, compound, armor, Now), "replaces it");

        // an expired treatment replaces nothing
        Assert.IsNull(ArmorTreatment.GetConfirmQuestion(ArmorTreatmentKind.HideDubbin, compound, armor, Now + 3600));
    }

    [TestMethod]
    public void OnlyArmorWithAnArmorLevel_TakesATreatment()
    {
        var compound = CreateTreatment(ArmorTreatmentKind.TemperingCompound, 270);

        Assert.IsNull(ArmorTreatment.GetTargetError(ArmorTreatmentKind.TemperingCompound, compound, CreateArmor(100)));
        Assert.IsNotNull(ArmorTreatment.GetTargetError(ArmorTreatmentKind.TemperingCompound, compound, CreateArmor(0)));

        var shield = CreateArmor(100);
        shield.SetProperty(PropertyInt.CombatUse, (int)CombatUse.Shield);
        Assert.IsNotNull(ArmorTreatment.GetTargetError(ArmorTreatmentKind.TemperingCompound, compound, shield));
    }

    [TestMethod]
    public void WieldCap_LimitsWhichArmorItFits()
    {
        var poor = CreateTreatment(ArmorTreatmentKind.HideDubbin, 125);
        var armor = CreateArmor(100);
        armor.SetProperty(PropertyInt.WieldRequirements, (int)WieldRequirement.RawAttrib);
        armor.SetProperty(PropertyInt.WieldDifficulty, 200);

        Assert.IsNotNull(ArmorTreatment.GetTargetError(ArmorTreatmentKind.HideDubbin, poor, armor));
        Assert.IsNull(ArmorTreatment.GetTargetError(ArmorTreatmentKind.HideDubbin, CreateTreatment(ArmorTreatmentKind.HideDubbin, 200), armor));
    }

    [TestMethod]
    public void UsedOnYourself_CoversWornArmor_SkippingOtherTreatments()
    {
        var compound = CreateTreatment(ArmorTreatmentKind.TemperingCompound, 270);
        var chest = CreateArmor(100, 0x80000010);
        var legs = CreateArmor(80, 0x80000011);
        var dubbined = CreateArmor(90, 0x80000012);
        var refreshed = CreateArmor(70, 0x80000013);
        var cloak = CreateArmor(0, 0x80000014);

        ArmorTreatment.Apply(dubbined, ArmorTreatmentKind.HideDubbin, Now);
        ArmorTreatment.Apply(refreshed, ArmorTreatmentKind.TemperingCompound, Now);

        var targets = ArmorTreatment.GetWornTargets(
            ArmorTreatmentKind.TemperingCompound,
            compound,
            [chest, legs, dubbined, refreshed, cloak],
            Now
        );

        CollectionAssert.AreEqual(new List<WorldObject> { chest, legs, refreshed }, targets);
    }

    [TestMethod]
    [DataRow(ArmorTreatmentKind.TemperingCompound, "Tempering Compound", "slashing, piercing and bludgeoning")]
    [DataRow(ArmorTreatmentKind.HideDubbin, "Hide Dubbin", "acid and cold")]
    [DataRow(ArmorTreatmentKind.FurLining, "Fur Lining", "fire and lightning")]
    public void Appraisal_ListsTheTreatmentAsAnAdditionalProperty(ArmorTreatmentKind kind, string name, string damageTypes)
    {
        var armor = CreateArmor(100);
        ArmorTreatment.Apply(armor, kind, Now);

        var property = ArmorTreatment.GetAppraisalProperty(armor, 0.10, Now + 60);

        Assert.IsNotNull(property);
        Assert.AreEqual(name, property.Value.Name);
        Assert.AreEqual(
            $"~ {name}: Raises this piece's protection against {damageTypes} by 10% of its own value. Wears off in 59m 0s.\n",
            property.Value.Description
        );
    }

    [TestMethod]
    public void Appraisal_ShowsNothing_WithoutAnActiveTreatment()
    {
        var armor = CreateArmor(100);

        Assert.IsNull(ArmorTreatment.GetAppraisalProperty(armor, 0.10, Now));

        ArmorTreatment.Apply(armor, ArmorTreatmentKind.FurLining, Now);

        Assert.IsNull(ArmorTreatment.GetAppraisalProperty(armor, 0.10, Now + ArmorTreatment.DurationSeconds));
    }

    private static WorldObject CreateArmor(int armorLevel, uint guid = 0x80000001)
    {
        return CreateItem(
            WeenieType.Clothing,
            new Dictionary<PropertyInt, int> { [PropertyInt.ItemType] = (int)ItemType.Armor, [PropertyInt.ArmorLevel] = armorLevel },
            guid
        );
    }

    private static WorldObject CreateTreatment(ArmorTreatmentKind kind, int maxWieldReq)
    {
        return CreateItem(
            WeenieType.Generic,
            new Dictionary<PropertyInt, int>
            {
                [PropertyInt.ArmorTreatmentKind] = (int)kind,
                [PropertyInt.CraftMaxWieldReq] = maxWieldReq,
            },
            0x80000002
        );
    }

    private static WorldObject CreateItem(WeenieType weenieType, Dictionary<PropertyInt, int> ints, uint guid)
    {
        var weenie = new Weenie
        {
            WeenieClassId = 999999,
            ClassName = "armortreatmenttest",
            WeenieType = weenieType,
            PropertiesInt = ints,
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "Test Item" },
        };

        return new GenericObject(weenie, new ObjectGuid(guid));
    }
}
