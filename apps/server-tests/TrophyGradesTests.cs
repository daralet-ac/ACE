using System.Collections.Generic;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Factories.Tables;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class TrophyGradesTests
{
    private const uint ObsidianHeart = 1055790;
    private const uint GearFamily = 1058090;

    [ClassInitialize]
    public static void Initialize(TestContext context)
    {
        TrophyGrades.GetWeenie = _ => null;
    }

    // the usual, 10% and rarest drops of each loot tier in TrophyQualityChance
    [TestMethod]
    [DataRow(0, 1, 125, "")]
    [DataRow(1, 1, 125, "")]
    [DataRow(1, 2, 125, "Superior ")]
    [DataRow(2, 1, 175, "Flawed ")]
    [DataRow(2, 2, 175, "")]
    [DataRow(2, 3, 175, "Superior ")]
    [DataRow(5, 4, 230, "Flawed ")]
    [DataRow(5, 5, 230, "")]
    [DataRow(5, 6, 230, "Superior ")]
    [DataRow(5, 7, 230, "Exquisite ")]
    [DataRow(7, 6, 270, "Flawed ")]
    [DataRow(7, 7, 270, "")]
    [DataRow(7, 10, 270, "Peerless ")]
    public void DroppedTrophy_MakesGearForTheCreaturesTier(int lootTier, int quality, int wieldDifficulty, string prefix)
    {
        var tier = TrophyGrades.GetTierFromLootTier(lootTier);

        Assert.AreEqual(wieldDifficulty, TrophyGrades.GetWieldDifficulty(tier));
        Assert.AreEqual(prefix, TrophyGrades.GetPrefix(quality, tier));
    }

    [TestMethod]
    public void OnlyQuality10_IsPeerless()
    {
        for (var tier = TrophyGrades.MinTier; tier <= TrophyGrades.MaxTier; tier++)
        {
            for (var quality = 1; quality <= 10; quality++)
            {
                Assert.AreEqual(quality == 10, TrophyGrades.GetPrefix(quality, tier) == "Peerless ");
            }
        }
    }

    [TestMethod]
    public void LootQualityMod_RisesWithQuality()
    {
        for (var quality = 5; quality <= 10; quality++)
        {
            Assert.IsTrue(TrophyGrades.GetLootQualityMod(quality, 6) <= TrophyGrades.GetLootQualityMod(quality + 1, 6));
        }

        Assert.IsTrue(TrophyGrades.GetLootQualityMod(5, 6) < TrophyGrades.GetLootQualityMod(6, 6));
        Assert.IsTrue(TrophyGrades.GetLootQualityMod(6, 6) < TrophyGrades.GetLootQualityMod(7, 6));
    }

    [TestMethod]
    [DataRow(5, "Ordinary Obsidian Heart", 5, "Obsidian Heart")]
    [DataRow(7, "Great Obsidian Heart", 7, "Obsidian Heart")]
    [DataRow(8, "Excellent Obsidian Heart", 7, "Superior Obsidian Heart")]
    [DataRow(10, "Peerless Obsidian Heart", 7, "Peerless Obsidian Heart")]
    public void TrophyWithoutATier_GetsTheOneItsQualityIsUsualFor(int quality, string name, int tier, string newName)
    {
        var trophy = CreateTrophy(ObsidianHeart + (uint)quality - 1, quality, name);

        Assert.AreEqual(tier, trophy.TrophyTier);
        Assert.AreEqual(newName, trophy.Name);
    }

    [TestMethod]
    public void SetSource_NamesTheTrophyAfterItsTierAndCreature()
    {
        var trophy = CreateTrophy(ObsidianHeart + 5, 6, "Good Obsidian Heart");

        TrophyGrades.SetSource(trophy, 5, "Obsidian Golem");

        Assert.AreEqual(5, trophy.TrophyTier);
        Assert.AreEqual("Superior Obsidian Golem Heart", trophy.Name);
    }

    [TestMethod]
    [DataRow("Skull", "Lich", "Lich Skull")]
    [DataRow("Armoredillo Spine", "Sandy Armoredillo", "Sandy Armoredillo Spine")]
    [DataRow("Mattekar Hide", "Greater Bull Mattekar ", "Greater Bull Mattekar Hide")]
    [DataRow("Old Bone", "Bleached Bones", "Bleached Bone")]
    [DataRow("Skull", null, "Skull")]
    [DataRow("Dire Mattekar Paw", "Dire Mattekar", "Dire Mattekar Paw")]
    public void CreatureName_ReplacesTheKindOfCreature(string trophyName, string creatureName, string name)
    {
        Assert.AreEqual(name, TrophyCreatureNames.Get(trophyName, creatureName));
    }

    [TestMethod]
    [DataRow("Unstable Magma Golem", 0x060D7107u)]
    [DataRow("Obsidian Golem", 0x06001FC5u)]
    public void SetSource_GivesTheHeartItsGolemsIcon(string creatureName, uint iconId)
    {
        var trophy = CreateTrophy(ObsidianHeart + 3, 4, "Crude Obsidian Heart");
        trophy.IconId = 0x06001FC5;

        TrophyGrades.SetSource(trophy, 4, creatureName);

        Assert.AreEqual(iconId, trophy.IconId);
    }

    [TestMethod]
    public void IconId_DependsOnTheTrophyAndTheCreature()
    {
        // retail's icons
        Assert.AreEqual(0x06001A75u, TrophyCreatureIcons.GetIconId("Armoredillo Spine", "Bronze Armoredillo"));
        Assert.AreEqual(0x06003498u, TrophyCreatureIcons.GetIconId("Gromnie Tooth", "Jade Gromnie"));

        Assert.AreNotEqual(
            TrophyCreatureIcons.GetIconId("Armoredillo Hide", "Tarn Armoredillo"),
            TrophyCreatureIcons.GetIconId("Armoredillo Spine", "Tarn Armoredillo")
        );
        Assert.IsNull(TrophyCreatureIcons.GetIconId("Skull", "Tarn Armoredillo"));
        Assert.IsNull(TrophyCreatureIcons.GetIconId("Skull", null));
    }

    [TestMethod]
    public void TrophiesFromDifferentCreaturesOrTiers_DontStack()
    {
        WorldObject Drop(int lootTier, string creatureName)
        {
            var trophy = CreateTrophy(ObsidianHeart + 3, 4, "Crude Obsidian Heart");
            TrophyGrades.SetSource(trophy, lootTier, creatureName);
            return trophy;
        }

        var golem = Drop(4, "Obsidian Golem");

        Assert.IsTrue(TrophyGrades.HaveSameSource(golem, Drop(4, "Obsidian Golem")));
        Assert.IsFalse(TrophyGrades.HaveSameSource(golem, Drop(5, "Obsidian Golem")));
        Assert.IsFalse(TrophyGrades.HaveSameSource(golem, Drop(4, "Unstable Magma Golem")));
    }

    [TestMethod]
    public void GetNameWithQuality_IgnoresTheTier()
    {
        // the weenie still has the quality's name
        var weenie = new Weenie
        {
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "Good Obsidian Heart" },
        };
        var trophy = CreateTrophy(ObsidianHeart + 5, 6, "Good Obsidian Heart");
        TrophyGrades.SetSource(trophy, 5, "Obsidian Golem");

        TrophyGrades.GetWeenie = _ => weenie;
        try
        {
            Assert.AreEqual("Good Obsidian Heart", TrophyGrades.GetNameWithQuality(trophy));
        }
        finally
        {
            TrophyGrades.GetWeenie = _ => null;
        }
    }

    [TestMethod]
    public void OtherItemsWithAQuality_AreLeftAlone()
    {
        var essence = CreateTrophy(1050000, 5, "Essence of Ordinary Obsidian Heart");

        TrophyGrades.SetSource(essence, 6, "Obsidian Golem");

        Assert.IsNull(essence.TrophyTier);
        Assert.AreEqual("Essence of Ordinary Obsidian Heart", essence.Name);
    }

    [TestMethod]
    public void GetGearWcid_PicksTheTiersItem()
    {
        var family = CreateGearFamily(10);

        // a quality 7 trophy from a level 50 creature makes 230 gear, not 250
        Assert.AreEqual(GearFamily + 5, TrophyGrades.GetGearWcid(GearFamily + 6, 5, family.GetValueOrDefault));

        // nothing makes the 50 item
        Assert.AreEqual(GearFamily + 1, TrophyGrades.GetGearWcid(GearFamily, 1, family.GetValueOrDefault));
        Assert.AreEqual(GearFamily + 7, TrophyGrades.GetGearWcid(GearFamily + 9, 7, family.GetValueOrDefault));
    }

    [TestMethod]
    public void GetGearWcid_UsesTheBestItemOfAShortFamily()
    {
        var family = CreateGearFamily(4);

        Assert.AreEqual(GearFamily + 3, TrophyGrades.GetGearWcid(GearFamily + 3, 4, family.GetValueOrDefault));
    }

    [TestMethod]
    [DataRow(1, 1u, 10)]
    [DataRow(5, 5u, 50)]
    [DataRow(7, 7u, 100)]
    public void GetGearWcid_PicksJewelryByItsRequiredLevel(int tier, uint index, int level)
    {
        int[] levels = [1, 10, 20, 30, 40, 50, 75, 100, 100, 100];
        var family = CreateGearFamily(10);

        for (var i = 0; i < levels.Length; i++)
        {
            var ring = family[GearFamily + (uint)i];
            ring.PropertiesInt[PropertyInt.WieldRequirements] = (int)WieldRequirement.Level;
            ring.PropertiesInt[PropertyInt.WieldDifficulty] = levels[i];
        }

        Assert.AreEqual(level, TrophyGrades.GetRequiredLevel(tier));
        Assert.AreEqual(GearFamily + index, TrophyGrades.GetGearWcid(GearFamily + 3, tier, family.GetValueOrDefault));
    }

    [TestMethod]
    public void GetGearWcid_LeavesOtherItemsAlone()
    {
        var shirt = CreateGearWeenie(GearFamily + 4, 5, null);
        var potion = CreateGearWeenie(377, 1, 125);
        potion.PropertiesBool.Clear();
        var weenies = new Dictionary<uint, Weenie> { [shirt.WeenieClassId] = shirt, [377] = potion };

        Assert.AreEqual(GearFamily + 4, TrophyGrades.GetGearWcid(GearFamily + 4, 2, weenies.GetValueOrDefault));
        Assert.AreEqual(377u, TrophyGrades.GetGearWcid(377, 2, weenies.GetValueOrDefault));
        Assert.AreEqual(1u, TrophyGrades.GetGearWcid(1, 2, weenies.GetValueOrDefault));
    }

    [TestMethod]
    public void ApplyToGear_TakesRatingsAndValueFromTheQuality_AndLuckFromTheRank()
    {
        var family = CreateGearFamily(10);
        var gear = new GenericObject(family[GearFamily + 5], new ObjectGuid(0x80000001));

        TrophyGrades.ApplyToGear(gear, family[GearFamily + 6], 7, 5);

        Assert.AreEqual("Exquisite Golem Jo", gear.Name);
        Assert.AreEqual(230, gear.WieldDifficulty);
        Assert.AreEqual(7, gear.GetProperty(PropertyInt.GearReprisal));
        Assert.AreEqual(4900, gear.Value);
        Assert.AreEqual(TrophyGrades.GetLootQualityMod(7, 5), gear.LootQualityMod);
    }

    private static Dictionary<uint, Weenie> CreateGearFamily(int count)
    {
        int[] difficulties = [50, 125, 175, 200, 215, 230, 250, 270, 270, 270];
        var family = new Dictionary<uint, Weenie>();

        for (var i = 0; i < count; i++)
        {
            var wcid = GearFamily + (uint)i;
            family[wcid] = CreateGearWeenie(wcid, i + 1, difficulties[i]);
        }

        return family;
    }

    private static Weenie CreateGearWeenie(uint wcid, int quality, int? wieldDifficulty)
    {
        var name = ACE.Server.Factories.LootGenerationFactory.GetTrophyQualityName(quality) + " Golem Jo";
        var weenie = new Weenie
        {
            WeenieClassId = wcid,
            ClassName = "test",
            WeenieType = WeenieType.Generic,
            PropertiesInt = new Dictionary<PropertyInt, int>
            {
                [PropertyInt.Value] = 100 * quality * quality,
                [PropertyInt.GearReprisal] = quality,
            },
            PropertiesBool = new Dictionary<PropertyBool, bool> { [PropertyBool.TrophyGear] = true },
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = name },
        };

        if (wieldDifficulty != null)
        {
            weenie.PropertiesInt[PropertyInt.WieldDifficulty] = wieldDifficulty.Value;
        }

        return weenie;
    }

    private static WorldObject CreateTrophy(uint wcid, int quality, string name)
    {
        var weenie = new Weenie
        {
            WeenieClassId = wcid,
            ClassName = "test",
            WeenieType = WeenieType.Generic,
            PropertiesInt = new Dictionary<PropertyInt, int> { [PropertyInt.TrophyQuality] = quality },
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = name },
        };

        return new GenericObject(weenie, new ObjectGuid(0x80000001));
    }
}
