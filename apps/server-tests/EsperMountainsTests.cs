using ACE.Server.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class EsperMountainsTests
{
    [TestMethod]
    public void AHitPaysForTheLowerOfTheTwoHeights()
    {
        Assert.AreEqual(1, EsperMountains.GetPaidShare(600, 600));
        Assert.AreEqual(1, EsperMountains.GetPaidShare(900, 600), "standing higher than the creature pays no more");
        Assert.AreEqual(0.5, EsperMountains.GetPaidShare(400, 600), 1e-9);
        Assert.AreEqual(0, EsperMountains.GetPaidShare(200, 600), "warm, indoors or below the cold");
        Assert.AreEqual(0, EsperMountains.GetPaidShare(600, 200), "the creature has no bonus to pay");
    }

    [TestMethod]
    public void HitsCountByTheirDamage()
    {
        Assert.AreEqual(0.75, EsperMountains.GetWeightedShare([(75, 1), (25, 0)]), 1e-9);
        Assert.AreEqual(0, EsperMountains.GetWeightedShare([]));
        Assert.AreEqual(0, EsperMountains.GetWeightedShare([(0, 1)]));
    }

    [TestMethod]
    public void DamageRemembersWhereItWasDealtFrom()
    {
        var info = new DamageHistoryInfo(TestObjects.Create());
        Assert.AreEqual(0, info.PaidShare);

        info.AddPlace(30, 1, true);
        info.AddPlace(10, 0, false);

        Assert.AreEqual(0.75, info.PaidShare, 1e-9);
        Assert.AreEqual(0.75, info.ColdShare, 1e-9);
    }

    [TestMethod]
    public void AWhiteoutStartsEveryPeriod()
    {
        const long hour = 3600;
        Assert.AreEqual((true, 6 * hour), EsperMountains.GetWhiteout(3 * hour, 3, 20));
        Assert.AreEqual((true, 6 * hour), EsperMountains.GetWhiteout(3 * hour + 20 * 60 - 1, 3, 20));
        Assert.AreEqual((false, 6 * hour), EsperMountains.GetWhiteout(3 * hour + 20 * 60, 3, 20));
        Assert.IsFalse(EsperMountains.GetWhiteout(3 * hour, 0, 20).Blowing);
    }

    [TestMethod]
    public void AFireBurnsOnItsOwnMinutesOrWhileTheMountainIsWarm()
    {
        Assert.IsTrue(EsperMountains.IsFireLit(1, false));
        Assert.IsTrue(EsperMountains.IsFireLit(0, true));
        Assert.IsFalse(EsperMountains.IsFireLit(0, false));
    }

    [TestMethod]
    public void FireNamesHaveTwoDigits()
    {
        Assert.AreEqual("esper_fire_03_minutes", EsperMountains.FireProperty(3));
        Assert.AreEqual("EsperFire14Lit", EsperMountains.FireEvent(14));
    }

    private static class TestObjects
    {
        public static ACE.Server.WorldObjects.WorldObject Create() =>
            new ACE.Server.WorldObjects.GenericObject(
                new ACE.Entity.Models.Weenie
                {
                    WeenieClassId = 999997,
                    ClassName = "espertest",
                    WeenieType = ACE.Entity.Enum.WeenieType.Generic,
                    PropertiesString = new System.Collections.Generic.Dictionary<ACE.Entity.Enum.Properties.PropertyString, string> { [ACE.Entity.Enum.Properties.PropertyString.Name] = "Test Item" },
                },
                new ACE.Entity.ObjectGuid(0x80000004)
            );
    }
}
