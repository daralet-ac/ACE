using System;
using ACE.Server.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class OlthoiSupplyDonationsTests
{
    private static readonly OlthoiSupplyDonations.Settings Defaults = new(18, 0.9, 0.05, 5, 250, 72);

    [TestMethod]
    public void OnlyTheSupplyLevelsAreCamps()
    {
        Assert.AreEqual("South", OlthoiSupplyDonations.GetCamp("olthoi_north_camp_south_supply_level"));
        Assert.IsNull(OlthoiSupplyDonations.GetCamp("olthoi_north_camp_south_supply_average"));
        Assert.IsNull(OlthoiSupplyDonations.GetCamp("fragment_stability_phase_one"));
        Assert.IsNull(OlthoiSupplyDonations.GetCamp(null));
    }

    [TestMethod]
    public void WorthFollowsTheTraffic()
    {
        Assert.AreEqual(1, OlthoiSupplyDonations.Worth(18, Defaults), 1e-9);
        Assert.AreEqual(Math.Pow(0.5, 0.9), OlthoiSupplyDonations.Worth(36, Defaults), 1e-9);
        Assert.AreEqual(Math.Pow(2, 0.9), OlthoiSupplyDonations.Worth(9, Defaults), 1e-9);
    }

    [TestMethod]
    public void WorthStaysWithinItsLimits()
    {
        Assert.AreEqual(5, OlthoiSupplyDonations.Worth(0, Defaults));
        Assert.AreEqual(5, OlthoiSupplyDonations.Worth(0.1, Defaults));
        Assert.AreEqual(0.05, OlthoiSupplyDonations.Worth(1_000_000, Defaults));
    }

    [TestMethod]
    public void OneDonationAddsAtLeastOneAndNeverMoreThanTheMost()
    {
        Assert.AreEqual(15, OlthoiSupplyDonations.Points(15, 1, Defaults));
        Assert.AreEqual(75, OlthoiSupplyDonations.Points(15, 5, Defaults));
        Assert.AreEqual(250, OlthoiSupplyDonations.Points(200, 5, Defaults));
        Assert.AreEqual(1, OlthoiSupplyDonations.Points(15, 0.05, Defaults));
    }

    [TestMethod]
    public void AverageSettlesAtTheSteadyRate()
    {
        var average = 0.0;

        // 20 points every hour for a month
        for (var hour = 0; hour < 24 * 30; hour++)
        {
            average = OlthoiSupplyDonations.Decay(average, 1, Defaults.AverageHours) + 20 / Defaults.AverageHours;
        }

        Assert.AreEqual(20, average, 0.2);
        Assert.AreEqual(average / Math.E, OlthoiSupplyDonations.Decay(average, 72, Defaults.AverageHours), 1e-9);
        Assert.AreEqual(average, OlthoiSupplyDonations.Decay(average, -5, Defaults.AverageHours), "a clock set back");
    }
}
