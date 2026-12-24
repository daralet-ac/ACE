using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ACE.Database.Models.Shard;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.MarketApi;
using ACE.Server.Commands.AdminCommands;
using ACE.Server.Market;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

/// <summary>
/// Tiers count from 0 to 7 in the server, as players see them. Tier 0 is a real tier, so "no tier" is null or -1
/// </summary>
[TestClass]
public class TierNumberingTests
{
    [TestMethod]
    public void Tier_IsWithTheOtherCustomInts()
    {
        // 10007 held tiers counted from 1, so a number left there must never be read as a tier
        Assert.AreEqual(560, (int)PropertyInt.Tier);
        Assert.IsFalse(Enum.IsDefined((PropertyInt)10007));
    }

    [TestMethod]
    [DataRow(1, 0)]
    [DataRow(10, 1)]
    [DataRow(50, 5)]
    [DataRow(100, 7)]
    public void MarketItem_TakesItsTierFromItsLevelRequirement(int level, int tier)
    {
        var ring = Create<GenericObject>(
            new()
            {
                [PropertyInt.ItemType] = (int)ItemType.Jewelry,
                [PropertyInt.WieldRequirements] = (int)WieldRequirement.Level,
                [PropertyInt.WieldDifficulty] = level,
            }
        );

        Assert.AreEqual(tier, MarketBroker.GetItemTier(ring, out _));
    }

    [TestMethod]
    public void UntieredMarketVendor_IsNotTheTier0Vendor()
    {
        var now = DateTime.UtcNow;
        var salvage = new PlayerMarketListing { Id = 1, MarketVendorTier = PlayerMarketVendorFilter.UntieredVendorTier, ExpiresAtUtc = now.AddDays(1) };
        var sword = new PlayerMarketListing { Id = 2, MarketVendorTier = 0, ItemTier = 0, ExpiresAtUtc = now.AddDays(1) };

        var repository = new PlayerMarketRepository();
        var listings = (IDictionary<int, PlayerMarketListing>)typeof(PlayerMarketRepository)
            .GetField("_listingsById", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(repository);
        listings[salvage.Id] = salvage;
        listings[sword.Id] = sword;

        Assert.AreSame(salvage, repository.GetListingsForVendorTier(PlayerMarketVendorFilter.UntieredVendorTier, now).Single());
        Assert.AreSame(sword, repository.GetListingsForVendorTier(0, now).Single());
    }

    [TestMethod]
    [DataRow(0, 6.0)]
    [DataRow(7, 20.0)]
    public void MarketBow_TakesItsTiersArrowDamage(int tier, double arrowDamage)
    {
        // WeaponType 8 is Bow, and a WeaponTime of 60 is one attack a second
        const string json = """{"WeenieType":3,"PropertiesInt":{"ItemType":256,"WeaponType":8,"WeaponTime":60}}""";

        var (listing, _) = MarketRepository.Describe(new SnapshotItemFacts(json, new Dictionary<string, object> { ["ItemTier"] = tier }));

        Assert.AreEqual(arrowDamage, listing.Dps.Value, 1e-6);
    }

    [TestMethod]
    public void TierPowerExport_WithTiersCountedFrom1_IsRefused()
    {
        const string row = "1\t351\t5\t46\t38\tNULL\tNULL\t1760000000";
        var path = Path.GetTempFileName();

        try
        {
            File.WriteAllText(path, $"id\twcid\tloot_tier\tdamage\tbase_damage\tdamage_mod\tbase_damage_mod\tcreated\n{row}\n");
            Assert.AreEqual(5, CorrectTierPowerDamage.ReadExport(path)[0].Tier);

            File.WriteAllText(path, $"id\twcid\ttier\tdamage\tbase_damage\tdamage_mod\tbase_damage_mod\tcreated\n{row}\n");
            Assert.ThrowsException<FormatException>(() => CorrectTierPowerDamage.ReadExport(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static T Create<T>(Dictionary<PropertyInt, int> ints)
        where T : WorldObject
    {
        var weenie = new Weenie
        {
            WeenieClassId = 999997,
            ClassName = "tiernumberingtest",
            PropertiesInt = ints,
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "Tier Numbering Item" },
        };

        return (T)Activator.CreateInstance(typeof(T), weenie, new ObjectGuid(0x80000003));
    }
}
