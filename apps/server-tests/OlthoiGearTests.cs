using System.Collections.Generic;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

/// <summary>
/// The gear made from olthoi body parts (OlthoiGear)
/// </summary>
[TestClass]
public class OlthoiGearTests
{
    [TestMethod]
    public void EachKindIsCountedOnItsOwn_BySlot()
    {
        WorldObject[] worn = [CreatePiece(1), CreatePiece(3), CreatePiece(3, 2), CreatePiece(null, 3), CreatePiece(9)];

        Assert.AreEqual(1, OlthoiGear.CountSlots(worn, OlthoiGearKind.Worker));
        Assert.AreEqual(0, OlthoiGear.CountSlots(worn, OlthoiGearKind.Soldier));
        Assert.AreEqual(3, OlthoiGear.CountSlots(worn, OlthoiGearKind.Lancer));
    }

    [TestMethod]
    public void SlotsAddUp()
    {
        Assert.AreEqual(1.0, OlthoiGear.GetDamageMod(0), 1e-9);
        Assert.AreEqual(0.97, OlthoiGear.GetDamageMod(3), 1e-9);
    }

    [TestMethod]
    public void OnlyOlthoiGearSaysSoOnAppraisal()
    {
        Assert.AreEqual("Olthoi Noble", OlthoiGear.GetAppraisalProperty(CreatePiece(4))?.Name);
        Assert.IsNull(OlthoiGear.GetAppraisalProperty(CreatePiece(null)));
        Assert.IsNull(OlthoiGear.GetAppraisalProperty(CreatePiece(9)));
    }

    [TestMethod]
    [DataRow(1, 3, "1.5% more maximum stamina and mana")]
    [DataRow(2, null, "1% less piercing damage taken")]
    [DataRow(3, 2, "2% less acid damage taken")]
    [DataRow(4, 2, "2% more maximum health")]
    public void AppraisalSaysWhatThePieceIsWorth(int kind, int? slots, string effect)
    {
        StringAssert.Contains(OlthoiGear.GetAppraisalProperty(CreatePiece(kind, slots))?.Description, effect);
    }

    private static WorldObject CreatePiece(int? kind, int? slots = null)
    {
        var weenie = new Weenie { WeenieType = WeenieType.Clothing, PropertiesInt = new Dictionary<PropertyInt, int>() };

        if (kind != null)
        {
            weenie.PropertiesInt[PropertyInt.OlthoiGearKind] = kind.Value;
        }

        if (slots != null)
        {
            weenie.PropertiesInt[PropertyInt.ArmorSlots] = slots.Value;
        }

        return new Clothing(weenie, new ObjectGuid(1));
    }
}
