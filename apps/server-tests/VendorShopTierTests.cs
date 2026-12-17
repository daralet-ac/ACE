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
    [DataRow("Holtburg", 1)]
    [DataRow("West Holtburg Outpost", 1)]
    [DataRow("Hebian-to", 2)]
    [DataRow("Hebian-To", 2)]
    [DataRow("Qalaba'r", 5)]
    [DataRow("Wai Jhou", 7)]
    [DataRow("WaiJhou", 7)]
    [DataRow("waijhou", 7)]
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
        Assert.AreEqual(0, Vendor.GetTownShopTier(town));
    }

    [TestMethod]
    public void AShopSellsTheListTiersBelowItsOwn()
    {
        Assert.IsTrue(Vendor.SellsDefaultItemTier(1, 0, false));
        Assert.IsFalse(Vendor.SellsDefaultItemTier(1, 1, false));
        Assert.IsTrue(Vendor.SellsDefaultItemTier(4, 2, false));

        // a shop with no tier stocks nothing from the list
        Assert.IsFalse(Vendor.SellsDefaultItemTier(0, 0, false));
    }

    [TestMethod]
    public void AnItemForOneTierOnlySellsThere()
    {
        Assert.IsTrue(Vendor.SellsDefaultItemTier(3, 2, true));
        Assert.IsFalse(Vendor.SellsDefaultItemTier(3, 1, true));
        Assert.IsFalse(Vendor.SellsDefaultItemTier(3, 3, true));
    }

    [TestMethod]
    public void NoTownStocksTheTopListTier()
    {
        // tier-7 stock is for vendors given a higher Tier, not for towns
        Assert.IsFalse(Vendor.SellsDefaultItemTier(7, 7, true));
        Assert.IsTrue(Vendor.SellsDefaultItemTier(7, 6, true));
    }
}
