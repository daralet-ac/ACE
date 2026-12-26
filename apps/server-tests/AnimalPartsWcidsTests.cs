using System.Linq;
using CreatureType = ACE.Entity.Enum.CreatureType;
using ACE.Server.Factories.Enum;
using ACE.Server.Factories.Tables.Wcids;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class AnimalPartsWcidsTests
{
    [TestMethod]
    public void Golem_DropsOnlyGolemRubble()
    {
        CollectionAssert.AreEqual(new[] { AnimalPartFamily.GolemRubble }, AnimalPartsWcids.GetFamilies(CreatureType.Golem).ToArray());
    }

    [TestMethod]
    public void Crystal_DropsOnlyCrystalSplinters()
    {
        CollectionAssert.AreEqual(new[] { AnimalPartFamily.CrystalSplinter }, AnimalPartsWcids.GetFamilies(CreatureType.Crystal).ToArray());
    }

    [TestMethod]
    public void Elementals_DropSpiritResidue_ShadowsDoNot()
    {
        CollectionAssert.AreEqual(new[] { AnimalPartFamily.SpiritResidue }, AnimalPartsWcids.GetFamilies(CreatureType.FireElemental).ToArray());
        CollectionAssert.DoesNotContain(AnimalPartsWcids.GetFamilies(CreatureType.Shadow).ToArray(), AnimalPartFamily.SpiritResidue);
    }

    [TestMethod]
    public void Tusker_RollsAmongMeatBonesHideAndSinew()
    {
        var families = AnimalPartsWcids.GetFamilies(CreatureType.Tusker);

        CollectionAssert.AreEquivalent(
            new[] { AnimalPartFamily.Meat, AnimalPartFamily.Bones, AnimalPartFamily.Hide, AnimalPartFamily.BeastSinew },
            families.ToArray()
        );
    }

    [TestMethod]
    public void Armoredillo_DropsChitin()
    {
        CollectionAssert.Contains(AnimalPartsWcids.GetFamilies(CreatureType.Armoredillo).ToArray(), AnimalPartFamily.Chitin);
    }

    [TestMethod]
    public void ZefirsAndPhyntosWasps_DropWings_BirdsDoNot()
    {
        CollectionAssert.AreEqual(new[] { AnimalPartFamily.Wing }, AnimalPartsWcids.GetFamilies(CreatureType.Zefir).ToArray());
        CollectionAssert.AreEquivalent(
            new[] { AnimalPartFamily.Chitin, AnimalPartFamily.Wing },
            AnimalPartsWcids.GetFamilies(CreatureType.PhyntosWasp).ToArray()
        );
        CollectionAssert.DoesNotContain(AnimalPartsWcids.GetFamilies(CreatureType.Chicken).ToArray(), AnimalPartFamily.Wing);
        CollectionAssert.DoesNotContain(AnimalPartsWcids.GetFamilies(CreatureType.Penguin).ToArray(), AnimalPartFamily.Wing);
    }

    [TestMethod]
    public void Humanoids_DropNothing()
    {
        Assert.AreEqual(0, AnimalPartsWcids.GetFamilies(CreatureType.Drudge).Count);
        Assert.AreEqual(WeenieClassName.undef, AnimalPartsWcids.Roll(5, CreatureType.Lugian));
    }

    [TestMethod]
    public void UnplacedAndUnknownCreatures_KeepHideMeatBone()
    {
        var expected = new[] { AnimalPartFamily.Hide, AnimalPartFamily.Meat, AnimalPartFamily.Bones };

        CollectionAssert.AreEquivalent(expected, AnimalPartsWcids.GetFamilies(null).ToArray());
        CollectionAssert.AreEquivalent(expected, AnimalPartsWcids.GetFamilies(CreatureType.Virindi).ToArray());
    }

    [TestMethod]
    public void LootTier_PicksMaterialTier_ZeroAndOneShareTheFirst()
    {
        Assert.AreEqual(WeenieClassName.golemrubble_crumbling, AnimalPartsWcids.GetItem(AnimalPartFamily.GolemRubble, -1));
        Assert.AreEqual(WeenieClassName.golemrubble_crumbling, AnimalPartsWcids.GetItem(AnimalPartFamily.GolemRubble, 0));
        Assert.AreEqual(WeenieClassName.golemrubble_crumbling, AnimalPartsWcids.GetItem(AnimalPartFamily.GolemRubble, 1));
        Assert.AreEqual(WeenieClassName.golemrubble_loose, AnimalPartsWcids.GetItem(AnimalPartFamily.GolemRubble, 2));
        Assert.AreEqual(WeenieClassName.golemrubble_normal, AnimalPartsWcids.GetItem(AnimalPartFamily.GolemRubble, 3));
        Assert.AreEqual(WeenieClassName.golemrubble_weighty, AnimalPartsWcids.GetItem(AnimalPartFamily.GolemRubble, 6));
        Assert.AreEqual(WeenieClassName.golemrubble_heavy, AnimalPartsWcids.GetItem(AnimalPartFamily.GolemRubble, 7));
        Assert.AreEqual(WeenieClassName.golemrubble_heavy, AnimalPartsWcids.GetItem(AnimalPartFamily.GolemRubble, 11));
        Assert.AreEqual(1, AnimalPartsWcids.GetMaterialTier(1));
        Assert.AreEqual(7, AnimalPartsWcids.GetMaterialTier(7));
    }

    [TestMethod]
    public void Roll_GolemAlwaysRubble()
    {
        for (var i = 0; i < 50; i++)
        {
            Assert.AreEqual(WeenieClassName.golemrubble_normal, AnimalPartsWcids.Roll(3, CreatureType.Golem));
        }
    }

    [TestMethod]
    public void CrystalsGolemsAndSpirits_ArePartsOnly()
    {
        Assert.IsTrue(AnimalPartsWcids.IsPartsOnly(CreatureType.Golem));
        Assert.IsTrue(AnimalPartsWcids.IsPartsOnly(CreatureType.Crystal));
        Assert.IsTrue(AnimalPartsWcids.IsPartsOnly(CreatureType.Wisp));
        Assert.IsTrue(AnimalPartsWcids.IsPartsOnly(CreatureType.FrostElemental));

        Assert.IsFalse(AnimalPartsWcids.IsPartsOnly(CreatureType.Shadow));
        Assert.IsFalse(AnimalPartsWcids.IsPartsOnly(CreatureType.Undead));
        Assert.IsFalse(AnimalPartsWcids.IsPartsOnly(CreatureType.Virindi));
        Assert.IsFalse(AnimalPartsWcids.IsPartsOnly(CreatureType.Olthoi));
        Assert.IsFalse(AnimalPartsWcids.IsPartsOnly(null));
    }

    [TestMethod]
    public void PlacedCreaturesWithLoot_GetBonusPart()
    {
        Assert.IsTrue(AnimalPartsWcids.GetsBonusPart(CreatureType.Olthoi));
        Assert.IsTrue(AnimalPartsWcids.GetsBonusPart(CreatureType.Zefir));
        Assert.IsTrue(AnimalPartsWcids.GetsBonusPart(CreatureType.Tusker));

        Assert.IsFalse(AnimalPartsWcids.GetsBonusPart(CreatureType.Golem));
        Assert.IsFalse(AnimalPartsWcids.GetsBonusPart(CreatureType.Drudge));
        Assert.IsFalse(AnimalPartsWcids.GetsBonusPart(CreatureType.Virindi));
        Assert.IsFalse(AnimalPartsWcids.GetsBonusPart(null));
    }

    [TestMethod]
    public void Knath_DropSinew()
    {
        CollectionAssert.AreEqual(
            new[] { AnimalPartFamily.BeastSinew },
            System.Linq.Enumerable.ToArray(AnimalPartsWcids.GetFamilies(CreatureType.Knathtead))
        );
        Assert.IsTrue(AnimalPartsWcids.GetsBonusPart(CreatureType.Knathtead));
    }

    [TestMethod]
    public void TierFollowsLevel()
    {
        Assert.AreEqual(0, AnimalPartsWcids.GetTierFromLevel(9));
        Assert.AreEqual(4, AnimalPartsWcids.GetTierFromLevel(48));
        Assert.AreEqual(5, AnimalPartsWcids.GetTierFromLevel(50));
        Assert.AreEqual(7, AnimalPartsWcids.GetTierFromLevel(126));
    }

    [TestMethod]
    public void Contains_KnowsEveryPart()
    {
        Assert.IsTrue(AnimalPartsWcids.Contains(WeenieClassName.wing_gossamer));
        Assert.IsTrue(AnimalPartsWcids.Contains(WeenieClassName.beasthide_tattered));
        Assert.IsTrue(AnimalPartsWcids.Contains(WeenieClassName.wing_iridescent));
        Assert.IsFalse(AnimalPartsWcids.Contains(WeenieClassName.undef));
    }
}
