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
    public void TheMountainWakesWhenEveryFireBurnsAndItHasRested()
    {
        Assert.IsTrue(EsperThaw.CanStart(14, false, 100, 100));
        Assert.IsFalse(EsperThaw.CanStart(13, false, 100, 100));
        Assert.IsFalse(EsperThaw.CanStart(14, true, 100, 100));
        Assert.IsFalse(EsperThaw.CanStart(14, false, 99, 100));
    }

    [TestMethod]
    public void TheFirestormRisesAfterTheDefenceAndIsWeakerForEachFireHeld()
    {
        var thaw = new EsperThaw(0, 900, 1800);

        Assert.IsFalse(thaw.Tick(899, 5));
        Assert.IsTrue(thaw.Tick(900, 5));
        Assert.AreEqual(EsperThawPhase.Firestorm, thaw.Phase);
        Assert.AreEqual(2, thaw.Strength);
        Assert.IsFalse(thaw.Tick(2699, 5));
        Assert.IsTrue(thaw.Tick(2700, 5));
        Assert.AreEqual(EsperThawPhase.None, thaw.Phase);

        Assert.AreEqual(3, EsperThaw.GetStrength(3));
        Assert.AreEqual(1, EsperThaw.GetStrength(8));
    }

    [TestMethod]
    public void HoldingEveryFireBringsTheFirestormAtOnce()
    {
        var thaw = new EsperThaw(0, 900, 1800);

        Assert.IsTrue(thaw.Tick(60, 14));
        Assert.AreEqual(1, thaw.Strength);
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
