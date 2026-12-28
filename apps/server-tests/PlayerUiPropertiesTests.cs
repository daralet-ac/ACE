using System.Collections.Generic;
using System.Linq;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.MarketApi;
using ACE.Server.Entity.PlayerUi;
using ACE.Server.Market;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

/// <summary>
/// The properties the Daralet plugin shows on an item, which should be those appraisal lists (AppraiseInfo)
/// </summary>
[TestClass]
public class PlayerUiPropertiesTests
{
    [TestMethod]
    public void AnArmorLiningShowsAsFrigidResistance()
    {
        var item = Create();
        item.SetProperty(PropertyInt.GearFrigidProtection, 2);

        CollectionAssert.AreEqual(new[] { "Frigid Resistance II" }, Properties(item));
    }

    [TestMethod]
    public void AJewelsRatingIsAddedToTheItems()
    {
        var item = Create();
        item.SetProperty(PropertyInt.GearThreatGain, 2);
        item.SetProperty(PropertyInt.JewelSockets, 2);
        SetJewel(item, 0, MaterialType.Agate, 3);
        SetJewel(item, 1, MaterialType.Turquoise, 4);

        CollectionAssert.AreEqual(new[] { "Provocation V", "Stalwart Defense IV" }, Properties(item));
    }

    [TestMethod]
    public void AnArmorImbueCountsItsSlots()
    {
        var item = Create();
        item.SetProperty(PropertyInt.ImbuedEffect, (int)ImbuedEffectType.ReducedPhysicalDamageTaken);
        item.SetProperty(PropertyInt.ArmorSlots, 3);

        CollectionAssert.AreEqual(new[] { "Armor Tempering III" }, Properties(item));
    }

    [TestMethod]
    public void SlayersAndAttuningAreListed()
    {
        var item = Create();
        item.SetProperty(PropertyInt.SlayerCreatureType, (int)CreatureType.Undead);
        item.SetProperty(PropertyFloat.SlayerDamageBonus, 1.2);
        item.SetProperty(PropertyBool.AttuneOnEquip, true);
        item.SetProperty(PropertyBool.AccountAttuned, true);

        CollectionAssert.AreEqual(new[] { "Undead Slayer", "Attune-on-Equip", "Account-attuned" }, Properties(item));
    }

    [TestMethod]
    public void TheManaAndComponentRatingsHaveAppraisalsNames()
    {
        var names = MarketRepository.GearRatingProperties.ToDictionary(p => p.Property, p => p.Name);

        Assert.AreEqual("Meticulous Magus", names["GearItemManaUsage"]);
        Assert.AreEqual("Thrifty Scholar", names["GearCompBurn"]);
    }

    /// <summary>As PlayerUiCorpseData.Describe has them: the listing's, completed</summary>
    private static List<string> Properties(WorldObject item)
    {
        var json = MarketListingSnapshotSerializer.TryCreateLiveSnapshotJson(item);
        var (listing, _) = MarketRepository.Describe(new SnapshotItemFacts(json, new Dictionary<string, object>()));

        return PlayerUiProperties.Complete(listing.Properties, item);
    }

    private static void SetJewel(WorldObject item, int socket, MaterialType material, int quality)
    {
        item.SetProperty(Jewel.SocketedJewelDetails[socket].JewelSocketMaterialIntId, (int)material);
        item.SetProperty(Jewel.SocketedJewelDetails[socket].JewelSocketQualityIntId, quality);
    }

    private static WorldObject Create()
    {
        var weenie = new Weenie { WeenieType = WeenieType.Clothing, PropertiesInt = new Dictionary<PropertyInt, int>() };
        weenie.PropertiesInt[PropertyInt.ItemType] = (int)ItemType.Armor;

        return new Clothing(weenie, new ObjectGuid(1));
    }
}
