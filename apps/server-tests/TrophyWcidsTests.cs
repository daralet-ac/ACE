using System.Linq;
using ACE.Entity.Enum;
using ACE.Server.Entity;
using ACE.Server.Factories;
using ACE.Server.Factories.Tables.Wcids;
using ACE.Server.Managers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class TrophyWcidsTests
{
    private const uint DamagedMattekarHide = 1055310;
    private const uint LegacyArmoredilloHide = 1054100;
    private const uint SturdyArmoredilloHide = 1070020; // qualities 2-4
    private const uint CopperHeart = 1055750;

    [TestMethod]
    public void GetEmoteMatchWcids_TriesOwnQualityBeforeBase()
    {
        CollectionAssert.AreEqual(
            new[] { DamagedMattekarHide + 9, DamagedMattekarHide },
            TrophyWcids.GetEmoteMatchWcids(DamagedMattekarHide + 9, 10)
        );
    }

    [TestMethod]
    public void GetEmoteMatchWcids_BaseQualityMatchesOnce()
    {
        CollectionAssert.AreEqual(
            new[] { DamagedMattekarHide },
            TrophyWcids.GetEmoteMatchWcids(DamagedMattekarHide, 1)
        );
    }

    [TestMethod]
    public void GetEmoteMatchWcids_LegacyTrophyUsesItsQuality()
    {
        var baseWcid = TrophyWcids.ToBaseTrophyWcid(LegacyArmoredilloHide);

        CollectionAssert.AreEqual(
            new[] { baseWcid + 4, baseWcid },
            TrophyWcids.GetEmoteMatchWcids(LegacyArmoredilloHide, 5)
        );
        CollectionAssert.AreEqual(new[] { baseWcid }, TrophyWcids.GetEmoteMatchWcids(LegacyArmoredilloHide, null));
    }

    [TestMethod]
    public void GetEmoteMatchWcids_OtherItemsMatchThemselves()
    {
        CollectionAssert.AreEqual(new uint[] { 273 }, TrophyWcids.GetEmoteMatchWcids(273, null));
    }

    [TestMethod]
    public void RetailFamilies_DontOverlapEachOtherOrTheGenerics()
    {
        var families = RetailTrophyFamilies.All;

        Assert.AreEqual(73, families.Count);
        Assert.AreEqual(families.Count, families.Select(f => f.BaseWcid).Distinct().Count());
        Assert.AreEqual(families.Count, families.Select(f => f.RetailWcid).Distinct().Count());
        Assert.AreEqual(families.Count, families.Select(f => f.Name).Distinct().Count());

        foreach (var family in families)
        {
            Assert.AreEqual(0u, family.BaseWcid % 10, family.Name);
            Assert.IsFalse(TrophyWcids.BaseWcids.Contains(family.BaseWcid), family.Name);
            Assert.IsTrue(family.MinQuality >= 1 && family.MinQuality <= family.MaxQuality && family.MaxQuality <= 10, family.Name);

            for (var quality = family.MinQuality; quality <= family.MaxQuality; quality++)
            {
                var wcid = TrophyWcids.GetTrophyWcid(family.BaseWcid, quality);
                Assert.AreEqual(family.BaseWcid, TrophyWcids.ToBaseTrophyWcid(wcid), family.Name);
                Assert.AreEqual(quality, TrophyWcids.GetTrophyQuality(wcid, family.BaseWcid), family.Name);
            }
        }
    }

    [TestMethod]
    public void GetTrophyWcid_RetailFamilyRoundsToAQualityThatExists()
    {
        Assert.AreEqual(SturdyArmoredilloHide + 1, TrophyWcids.GetTrophyWcid(SturdyArmoredilloHide, 1));
        Assert.AreEqual(SturdyArmoredilloHide + 2, TrophyWcids.GetTrophyWcid(SturdyArmoredilloHide, 3));
        Assert.AreEqual(SturdyArmoredilloHide + 3, TrophyWcids.GetTrophyWcid(SturdyArmoredilloHide, 10));
    }

    [TestMethod]
    public void RollTrophyWcid_RetailFamilyStaysInRangeWithFrigidBonus()
    {
        for (var tier = 1; tier <= 8; tier++)
        {
            for (var i = 0; i < 50; i++)
            {
                var wcid = LootGenerationFactory.RollTrophyWcid(SturdyArmoredilloHide + 1, tier, 5.0f);
                Assert.IsTrue(wcid >= SturdyArmoredilloHide + 1 && wcid <= SturdyArmoredilloHide + 3, $"Tier {tier} rolled {wcid}");
            }
        }
    }

    [TestMethod]
    public void GetEmoteMatchWcids_RetailFamilyFallsBackToItsRetailItem()
    {
        CollectionAssert.AreEqual(
            new uint[] { SturdyArmoredilloHide + 3, SturdyArmoredilloHide + 1, 8471 },
            TrophyWcids.GetEmoteMatchWcids(SturdyArmoredilloHide + 3, 4)
        );
        CollectionAssert.AreEqual(
            new uint[] { SturdyArmoredilloHide + 1, 8471 },
            TrophyWcids.GetEmoteMatchWcids(SturdyArmoredilloHide + 1, 2)
        );
    }

    [TestMethod]
    public void HeldRetailItems_AreNotQualityTrophies()
    {
        foreach (var family in RetailTrophyFamilies.All)
        {
            Assert.AreEqual(0u, TrophyWcids.ToBaseTrophyWcid(family.RetailWcid), family.Name);
            CollectionAssert.AreEqual(new[] { family.RetailWcid }, TrophyWcids.GetEmoteMatchWcids(family.RetailWcid, null));
        }
    }

    [TestMethod]
    public void GetEssenceBaseWcid_RetailFamilyUsesItsGenericTrophy()
    {
        Assert.AreEqual(
            (uint)WeenieClassName.W_ARMOREDILLOHIDETROPHY_CLASS,
            TrophyWcids.GetEssenceBaseWcid(SturdyArmoredilloHide + 2)
        );
        Assert.AreEqual(DamagedMattekarHide, TrophyWcids.GetEssenceBaseWcid(DamagedMattekarHide + 9));
        Assert.AreEqual(CopperHeart, TrophyWcids.GetEssenceBaseWcid(CopperHeart + 3));
    }

    [TestMethod]
    public void GetRetailRecipePairs_TriesTheRetailItemOnEitherSide()
    {
        const uint carvingTool = 9295;

        CollectionAssert.AreEqual(
            new[] { (carvingTool, 3670u) },
            RecipeManager.GetRetailRecipePairs(carvingTool, CopperHeart + 3).ToArray()
        );
        CollectionAssert.AreEqual(
            new[] { (3670u, carvingTool) },
            RecipeManager.GetRetailRecipePairs(CopperHeart, carvingTool).ToArray()
        );
        CollectionAssert.AreEqual(
            new[] { (CopperHeart, 4241u), (3670u, DamagedMattekarHide), (3670u, 4241u) },
            RecipeManager.GetRetailRecipePairs(CopperHeart, DamagedMattekarHide).ToArray()
        );
        Assert.AreEqual(0, RecipeManager.GetRetailRecipePairs(carvingTool, 273).Count());
    }

    [TestMethod]
    public void TrophyTypeRank_RetailFamilyFollowsItsGenericTrophy()
    {
        var generic = ItemSortOrder.TrophyTypeRank((uint)WeenieClassName.W_ARMOREDILLOHIDETROPHY_CLASS);
        var family = ItemSortOrder.TrophyTypeRank(SturdyArmoredilloHide + 2);
        var nextGeneric = ItemSortOrder.TrophyTypeRank((uint)WeenieClassName.W_ARMOREDILLOSPINE_CLASS);

        Assert.IsTrue(generic < family && family < nextGeneric);
        Assert.AreEqual(family, ItemSortOrder.TrophyTypeRank(SturdyArmoredilloHide + 1));
    }
}
