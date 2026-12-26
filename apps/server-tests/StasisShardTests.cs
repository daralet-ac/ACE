using System.Collections.Generic;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class StasisShardTests
{
    [TestMethod]
    [DataRow(SigilTrinketColor.Blue, 1)]
    [DataRow(SigilTrinketColor.Yellow, 2)]
    [DataRow(SigilTrinketColor.Red, 4)]
    public void BetterTrinketsTakeMore(SigilTrinketColor color, int cost)
    {
        var trinket = CreateTrinket(color, 10);

        Assert.IsNull(StasisShard.GetTargetError(trinket, cost));
        Assert.IsNotNull(StasisShard.GetTargetError(trinket, cost - 1));
    }

    [TestMethod]
    public void FullTrinketsAndOtherItemsAreRefused()
    {
        Assert.IsNotNull(StasisShard.GetTargetError(CreateTrinket(SigilTrinketColor.Blue, 500), 10));
        Assert.IsNotNull(StasisShard.GetTargetError(new GenericObject(CreateWeenie(WeenieType.Generic, 0, 10), new ObjectGuid(0x80000006)), 10));
    }

    [TestMethod]
    public void ItFillsTheTrinketAndLeavesTheRingBonus()
    {
        var trinket = CreateTrinket(SigilTrinketColor.Red, 0);
        trinket.SetSigilTrinketBonusStat(2, 5);

        trinket.RechargeFully(null);

        Assert.AreEqual(500, (int)trinket.Structure);
        Assert.AreEqual(2, trinket.SigilTrinketBonusStat);
        Assert.AreEqual(5, trinket.SigilTrinketBonusStatAmount);
        Assert.AreEqual(5, trinket.GearCritDamage);
    }

    [TestMethod]
    public void AFightLastsTenSecondsFromTheLastAttackEitherWay()
    {
        Assert.IsTrue(StasisShard.IsFighting(100, 91, 0));
        Assert.IsTrue(StasisShard.IsFighting(100, 0, 91));
        Assert.IsFalse(StasisShard.IsFighting(100, 90, 90));
        Assert.IsFalse(StasisShard.IsFighting(100, 0, 0));
    }

    private static SigilTrinket CreateTrinket(SigilTrinketColor color, int structure) =>
        new(CreateWeenie(WeenieType.SigilTrinket, (int)color, structure), new ObjectGuid(0x80000005));

    private static Weenie CreateWeenie(WeenieType weenieType, int color, int structure) =>
        new()
        {
            WeenieClassId = 999996,
            ClassName = "stasisshardtest",
            WeenieType = weenieType,
            PropertiesInt = new Dictionary<PropertyInt, int>
            {
                [PropertyInt.ItemType] = (int)ItemType.Jewelry,
                [PropertyInt.SigilTrinketColor] = color,
                [PropertyInt.Structure] = structure,
                [PropertyInt.MaxStructure] = 500,
            },
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "Test Trinket" },
        };
}
