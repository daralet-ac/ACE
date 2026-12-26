using System.Linq;
using ACE.Entity;
using ACE.Server.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class ShroudedRegionsTests
{
    [TestMethod]
    public void RowsAreRangesOfLandblocks()
    {
        CollectionAssert.AreEqual(
            new ushort[] { 0x72C5, 0x72C6, 0x72C7, 0x72D0 },
            ShroudedRegion.ParseRow("72: C5-C7 D0").ToArray()
        );
    }

    [TestMethod]
    public void RegionsHaveAllTheirLandblocks()
    {
        Assert.AreEqual(789, ShroudedRegions.Esper.Count);
        Assert.AreEqual(1010, ShroudedRegions.OlthoiNorth.Count);
    }

    [TestMethod]
    public void CampsAreInsideAndTownsOutside()
    {
        // Merewin, Jabir and Lai Lin
        Assert.IsTrue(ShroudedRegions.OlthoiNorth.Contains(0xD3D4));
        Assert.IsTrue(ShroudedRegions.OlthoiNorth.Contains(0xD7B9));
        Assert.IsTrue(ShroudedRegions.OlthoiNorth.Contains(0xC0C8));

        // the Coruscating Crystal
        Assert.IsTrue(ShroudedRegions.Esper.Contains(0x72D2));

        // Every place players are sent back to is outside
        foreach (var region in ShroudedRegions.All)
        {
            var (x, y) = EsperMountainsZone.NsEwToWorld(region.Exit.NorthSouth, region.Exit.EastWest);
            var exit = (ushort)(((int)(x / 192) << 8) | (int)(y / 192));

            Assert.IsNull(ShroudedRegions.Find(new LandblockId((uint)exit << 16 | 0xFFFF)), $"{region.Name}: {exit:X4}");
        }

        // Stonehold and Crater Village
        foreach (var (ns, ew) in new[] { (68.95f, -21.75f), (64.77f, 13.35f) })
        {
            var (x, y) = EsperMountainsZone.NsEwToWorld(ns, ew);
            Assert.IsFalse(ShroudedRegions.Esper.Contains((ushort)(((int)(x / 192) << 8) | (int)(y / 192))));
        }
    }

    [TestMethod]
    public void OnlyTheOutermostLandblocksAreEdge()
    {
        var region = new ShroudedRegion("test", "Test", (0, 0), ["10: 10-14", "11: 10-14", "12: 10-14", "13: 10-14", "14: 10-14"]);

        Assert.IsTrue(region.IsEdge(0x1010));
        Assert.IsTrue(region.IsEdge(0x1210));
        Assert.IsFalse(region.IsEdge(0x1111));
        Assert.IsFalse(region.IsEdge(0x1212));
        Assert.IsFalse(region.IsEdge(0x2020));
    }

    [TestMethod]
    public void NothingIsOnUntilTheSettingNamesIt()
    {
        Assert.IsFalse(ShroudedRegions.IsOn(ShroudedRegions.Esper, ""));
        Assert.IsFalse(ShroudedRegions.IsOn(ShroudedRegions.Esper, "olthoi"));
        Assert.IsTrue(ShroudedRegions.IsOn(ShroudedRegions.Esper, "olthoi, Esper"));
    }
}
