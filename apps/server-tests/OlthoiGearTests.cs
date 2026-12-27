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
    public void EachKindIsCountedOnItsOwn()
    {
        WorldObject[] worn = [CreatePiece(1), CreatePiece(3), CreatePiece(3), CreatePiece(null), CreatePiece(9)];

        Assert.AreEqual(1, OlthoiGear.Count(worn, OlthoiGearKind.Worker));
        Assert.AreEqual(0, OlthoiGear.Count(worn, OlthoiGearKind.Soldier));
        Assert.AreEqual(2, OlthoiGear.Count(worn, OlthoiGearKind.Lancer));
    }

    [TestMethod]
    public void PiecesAddUp()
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

    private static WorldObject CreatePiece(int? kind)
    {
        var weenie = new Weenie { WeenieType = WeenieType.Clothing, PropertiesInt = new Dictionary<PropertyInt, int>() };

        if (kind != null)
        {
            weenie.PropertiesInt[PropertyInt.OlthoiGearKind] = kind.Value;
        }

        return new Clothing(weenie, new ObjectGuid(1));
    }
}
