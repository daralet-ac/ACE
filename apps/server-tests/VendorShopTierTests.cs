using ACE.Server.Factories.Tables;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

/// <summary>
/// Which towns give which shop tier, and which tiers of a vendor type's list a shop stocks
/// </summary>
[TestClass]
public class VendorShopTierTests
{
    [DataTestMethod]
    [DataRow("Holtburg", 0)]
    [DataRow("West Holtburg Outpost", 0)]
    [DataRow("Hebian-to", 1)]
    [DataRow("Hebian-To", 1)]
    [DataRow("Qalaba'r", 4)]
    [DataRow("Wai Jhou", 6)]
    [DataRow("WaiJhou", 6)]
    [DataRow("waijhou", 6)]
    public void TownsAreMatchedWithoutSpacesCaseOrPunctuation(string town, int tier)
    {
        Assert.AreEqual(tier, Vendor.GetTownShopTier(town));
    }

    [DataTestMethod]
    [DataRow("Kryst")]
    [DataRow("East Glenden Wood Outpost")]
    [DataRow("")]
    [DataRow(null)]
    public void AnUnknownTownGivesNoTier(string town)
    {
        Assert.IsNull(Vendor.GetTownShopTier(town));
    }

    [TestMethod]
    public void AShopSellsTheListTiersUpToItsOwn()
    {
        Assert.IsTrue(Vendor.SellsDefaultItemTier(0, 0, false));
        Assert.IsFalse(Vendor.SellsDefaultItemTier(0, 1, false));
        Assert.IsTrue(Vendor.SellsDefaultItemTier(3, 2, false));

        // a shop with no tier (-1) stocks nothing from the list
        Assert.IsFalse(Vendor.SellsDefaultItemTier(-1, 0, false));
    }

    [TestMethod]
    public void AnItemForOneTierOnlySellsThere()
    {
        Assert.IsTrue(Vendor.SellsDefaultItemTier(2, 2, true));
        Assert.IsFalse(Vendor.SellsDefaultItemTier(2, 1, true));
        Assert.IsFalse(Vendor.SellsDefaultItemTier(2, 3, true));
    }

    [TestMethod]
    public void NoTownStocksTheTopListTier()
    {
        // tier-7 stock is for vendors given a higher Tier, not for towns
        Assert.IsFalse(Vendor.SellsDefaultItemTier(6, 7, true));
        Assert.IsTrue(Vendor.SellsDefaultItemTier(6, 6, true));
    }

    [DataTestMethod]
    [DataRow(9377u)] // Wrapped Bundle of Arrowshafts
    [DataRow(4585u)] // Bundle of Arrowshafts
    [DataRow(15297u)] // Bundle of Long Sticks
    [DataRow(4586u)] // Bundle of Arrowheads
    [DataRow(9366u)] // Wrapped Bundle of Frog Crotch Arrowheads
    [DataRow(1052151u)] // Daralet Frog Crotch Arrowheads
    [DataRow(1052199u)] // Daralet Tempest Arrowheads
    public void FletchingPartsAreNeverSold(uint wcid)
    {
        Assert.IsTrue(VendorBaseItems.IsCraftedOnly(wcid));
    }

    [DataTestMethod]
    [DataRow(1052001u)] // Frog Crotch Arrow
    [DataRow(9295u)] // Intricate Carving Tool
    [DataRow(5778u)] // Whittling Knife
    [DataRow(1052200u)]
    public void FinishedAmmoAndToolsAreStillSold(uint wcid)
    {
        Assert.IsFalse(VendorBaseItems.IsCraftedOnly(wcid));
    }
}
