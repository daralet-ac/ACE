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
    public void FrostbiteBuildsFasterHigherUp()
    {
        Assert.AreEqual(0, EsperMountains.GetFrostbiteRate(200), "warm, indoors or below the cold");
        Assert.AreEqual(1, EsperMountains.GetFrostbiteRate(201));
        Assert.AreEqual(1, EsperMountains.GetFrostbiteRate(300));
        Assert.AreEqual(2, EsperMountains.GetFrostbiteRate(301));
        Assert.AreEqual(3, EsperMountains.GetFrostbiteRate(432));
    }

    [TestMethod]
    public void TheAirBitesForTheHeightOverTheDivisor()
    {
        Assert.AreEqual(300, EsperMountains.GetColdDamage(500, 1), 1e-3);
        Assert.AreEqual(150, EsperMountains.GetColdDamage(500, 2), 1e-3);
        Assert.AreEqual(200, EsperMountains.GetColdDamage(500, 1.5), 1e-3);
        Assert.AreEqual(0, EsperMountains.GetColdDamage(150, 2), "below the cold");
        Assert.AreEqual(300, EsperMountains.GetColdDamage(500, 0), 1e-3, "a bad divisor counts as 1");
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
    public void TheNextWhiteoutStartsAGapAfterTheLastOneBegan()
    {
        const long length = 1800;
        const long gap = 9000;
        Assert.AreEqual(5000, EsperMountains.GetWhiteoutStart(5000, 1000, length, gap), "still to come");
        Assert.AreEqual(5000, EsperMountains.GetWhiteoutStart(5000, 6799, length, gap), "blowing");
        Assert.AreEqual(14000, EsperMountains.GetWhiteoutStart(5000, 6800, length, gap), "over");
        Assert.AreEqual(59000, EsperMountains.GetWhiteoutStart(5000, 50000, length, gap), "the server was down for long");
        Assert.AreEqual(10000, EsperMountains.GetWhiteoutStart(0, 1000, length, gap), "the first ever");
    }

    [TestMethod]
    public void AFireBurnsOnItsOwnMinutesOrWhileTheMountainIsWarm()
    {
        Assert.IsTrue(EsperMountains.IsFireLit(1, false));
        Assert.IsTrue(EsperMountains.IsFireLit(0, true));
        Assert.IsFalse(EsperMountains.IsFireLit(0, false));
    }

    [TestMethod]
    public void AStormThatWaitsForTheThawStillWarns()
    {
        Assert.AreEqual(9000, EsperMountains.HoldWhiteout(9000, 1000), "not due yet");
        Assert.IsTrue(EsperMountains.HoldWhiteout(1000, 1000) > 1300, "due now");
        Assert.IsTrue(EsperMountains.HoldWhiteout(500, 1000) > 1300, "overdue");
    }

    [TestMethod]
    public void TheFirestormIsGreaterForEachFireHeld()
    {
        Assert.AreEqual(1, EsperFirestorm.GetStrength(0));
        Assert.AreEqual(1, EsperFirestorm.GetStrength(3));
        Assert.AreEqual(2, EsperFirestorm.GetStrength(4));
        Assert.AreEqual(3, EsperFirestorm.GetStrength(8));

        StringAssert.StartsWith(EsperFirestorm.DescribeRise(0), "No fire was held");
        StringAssert.StartsWith(EsperFirestorm.DescribeRise(1), "One fire was held");
        StringAssert.Contains(EsperFirestorm.DescribeRise(9), "great Firestorm");
    }

    [TestMethod]
    public void PlayersHearHowNearTheFirestormIs()
    {
        StringAssert.Contains(EsperFirestorm.Describe(true, 9999, 0), "awake");
        StringAssert.Contains(EsperFirestorm.Describe(false, 3 * 3600, 0), "less than 3 hours");
        StringAssert.Contains(EsperFirestorm.Describe(false, 3601, 0), "less than 2 hours");
        StringAssert.Contains(EsperFirestorm.Describe(false, 3600, 0), "less than 60 minutes");
        StringAssert.Contains(EsperFirestorm.Describe(false, 30, 2), "less than 10 minutes");
        StringAssert.Contains(EsperFirestorm.Describe(false, 0, 0.49), "quiet");
        StringAssert.Contains(EsperFirestorm.Describe(false, 0, 0.5), "stirring");
        StringAssert.Contains(EsperFirestorm.Describe(false, 0, 1), "close to waking");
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
