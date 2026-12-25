using System;
using System.Collections.Generic;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Factories;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class ArenaGearTests
{
    [TestMethod]
    public void MatchStats_AreReadOverTheItemsOwnAndLeaveThemAlone()
    {
        var axe = CreateAxe(tier: 5, damage: 200);
        axe.SetProperty(PropertyInt.ImbuedEffect, (int)ImbuedEffectType.CripplingBlow);

        var stats = new MatchStats();
        stats.Ints[PropertyInt.Damage] = 50;
        stats.Ints[PropertyInt.ImbuedEffect] = null;
        stats.Floats[PropertyFloat.DamageVariance] = 0.3;
        axe.SetMatchStats(stats);

        Assert.AreEqual(50, axe.Damage);
        Assert.AreEqual(50, axe.GetAllPropertyInt()[PropertyInt.Damage]);
        Assert.AreEqual(0.3, axe.GetProperty(PropertyFloat.DamageVariance));
        Assert.IsNull(axe.GetProperty(PropertyInt.ImbuedEffect));
        Assert.IsFalse(axe.GetAllPropertyInt().ContainsKey(PropertyInt.ImbuedEffect));
        Assert.AreEqual(200, axe.Biota.PropertiesInt[PropertyInt.Damage], "what is saved is the item's own");

        axe.SetMatchStats(null);

        Assert.AreEqual(200, axe.Damage);
        Assert.AreEqual((int)ImbuedEffectType.CripplingBlow, axe.GetProperty(PropertyInt.ImbuedEffect));
    }

    [TestMethod]
    [DataRow(10, 1)]
    [DataRow(49, 4)]
    [DataRow(50, 5)]
    [DataRow(126, 7)]
    public void Weapon_HasTheBottomRollOfTheTierForTheWearersLevel(int level, int tier)
    {
        var good = CreateAxe(tier: 7, damage: 900);
        good.NumTimesTinkered = 10;
        good.SetProperty(PropertyInt.ImbuedEffect, (int)ImbuedEffectType.CripplingBlow);
        good.WeaponOffense = 1.5;
        var poor = CreateAxe(tier: 1, damage: 3);
        poor.WeaponOffense = 1.01;

        Apply(good, level);
        Apply(poor, level);

        var (minimum, _) = LootGenerationFactory.GetMeleeDamageRollRange(CreateAxe(tier, 1), tier);

        Assert.AreEqual(Math.Max(1, (int)Math.Round(minimum)), good.Damage);
        Assert.AreEqual(good.Damage, poor.Damage);
        Assert.AreEqual(good.WeaponOffense, poor.WeaponOffense);
        Assert.IsTrue(good.WeaponOffense is > 1.1 and < 1.5);
        Assert.IsNull(good.GetProperty(PropertyInt.ImbuedEffect));
    }

    [TestMethod]
    public void Armor_TinkersDontCountAndHigherLevelsGetMore()
    {
        var plain = CreateArmor(armorLevel: 100);
        var tinkered = CreateArmor(armorLevel: 900);
        tinkered.NumTimesTinkered = 10;

        Apply(plain, 50);
        Apply(tinkered, 50);
        Assert.AreEqual(plain.ArmorLevel, tinkered.ArmorLevel);
        Assert.AreEqual(plain.WardLevel, tinkered.WardLevel);
        Assert.IsTrue(plain.ArmorLevel > 0);

        var higher = CreateArmor(armorLevel: 100);
        Apply(higher, 100);
        Assert.IsTrue(higher.ArmorLevel > plain.ArmorLevel);
    }

    [TestMethod]
    public void Jewels_WorkAtTheLowestQuality()
    {
        var axe = CreateAxe(tier: 5, damage: 100);
        var quality = Jewel.SocketedJewelDetails[0].JewelSocketQualityIntId;
        axe.SetProperty(quality, 10);

        Apply(axe, 50);

        Assert.AreEqual(1, axe.GetProperty(quality));
        Assert.AreEqual(10, axe.Biota.PropertiesInt[quality]);
    }

    [TestMethod]
    public void Trinkets_BonusStatDoesntCount()
    {
        foreach (var property in new[] { PropertyInt.GearCrit, PropertyInt.GearCritDamage, PropertyInt.GearDamageResist, PropertyInt.GearMaxHealth, PropertyInt.WardLevel })
        {
            var weenie = new Weenie
            {
                WeenieClassId = 999999,
                ClassName = "arenatrinkettest",
                WeenieType = WeenieType.SigilTrinket,
                PropertiesInt = new Dictionary<PropertyInt, int> { [property] = 5 },
                PropertiesFloat = new Dictionary<PropertyFloat, double>(),
                PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "Trinket" },
            };
            var trinket = new SigilTrinket(weenie, new ObjectGuid(0x80000001));
            Assert.AreEqual(5, trinket.GetProperty(property));

            Apply(trinket, 100);
            Assert.IsNull(trinket.GetProperty(property), property.ToString());

            trinket.SetMatchStats(null);
            Assert.AreEqual(5, trinket.GetProperty(property), property.ToString());
        }
    }

    private static void Apply(WorldObject item, int level)
    {
        item.SetMatchStats(LootGenerationFactory.GetArenaStats(item, level));
    }

    private static WorldObject CreateAxe(int tier, int damage)
    {
        return CreateItem(
            WeenieType.MeleeWeapon,
            ItemType.MeleeWeapon,
            new()
            {
                [PropertyInt.Damage] = damage,
                [PropertyInt.WeaponTime] = 59,
                [PropertyInt.WeaponSkill] = (int)Skill.Axe,
                [PropertyInt.Tier] = tier,
                [PropertyInt.ItemWorkmanship] = 5,
            },
            new() { [PropertyFloat.DamageVariance] = 0.6 }
        );
    }

    private static WorldObject CreateArmor(int armorLevel)
    {
        return CreateItem(
            WeenieType.Clothing,
            ItemType.Armor,
            new()
            {
                [PropertyInt.ArmorLevel] = armorLevel,
                [PropertyInt.WardLevel] = armorLevel / 10,
                [PropertyInt.ArmorWeightClass] = (int)ArmorWeightClass.Heavy,
                [PropertyInt.ArmorSlots] = 1,
                [PropertyInt.Tier] = 5,
                [PropertyInt.ItemWorkmanship] = 5,
            },
            new() { [PropertyFloat.ArmorModVsSlash] = 1.0 }
        );
    }

    private static WorldObject CreateItem(
        WeenieType weenieType,
        ItemType itemType,
        Dictionary<PropertyInt, int> ints,
        Dictionary<PropertyFloat, double> floats
    )
    {
        ints[PropertyInt.ItemType] = (int)itemType;

        var weenie = new Weenie
        {
            WeenieClassId = 999999,
            ClassName = "arenageartest",
            WeenieType = weenieType,
            PropertiesInt = ints,
            PropertiesFloat = floats,
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "Arena Item" },
        };

        return new GenericObject(weenie, new ObjectGuid(0x80000001));
    }
}
