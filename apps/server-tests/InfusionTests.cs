using System.Collections.Generic;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

/// <summary>
/// The swarm venoms, Frigid Shard and Rime Core (Infusion)
/// </summary>
[TestClass]
public class InfusionTests
{
    [TestMethod]
    public void BetterGearTakesMore()
    {
        Assert.AreEqual(1, Infusion.GetCost(0));
        Assert.AreEqual(1, Infusion.GetCost(5));
        Assert.AreEqual(2, Infusion.GetCost(6));
        Assert.AreEqual(3, Infusion.GetCost(7));

        Assert.AreEqual(2, Infusion.GetCost(CreateArmor(wieldDifficulty: 250)));
        Assert.AreEqual(3, Infusion.GetCost(CreateArmor(wieldDifficulty: 270)));
    }

    [TestMethod]
    public void ProtectionStopsAtTheCap()
    {
        var armor = CreateArmor();

        Assert.AreEqual(0, Infusion.GetProtectionBonus(armor, DamageType.Acid, 0.8));

        Infusion.Apply(armor, InfusionKind.WorkerVenom);

        Assert.AreEqual(0.2, Infusion.GetProtectionBonus(armor, DamageType.Acid, 0.8), 1e-9);
        Assert.AreEqual(0.1, Infusion.GetProtectionBonus(armor, DamageType.Acid, 1.1), 1e-9);
        Assert.AreEqual(0, Infusion.GetProtectionBonus(armor, DamageType.Acid, 1.5));
        Assert.AreEqual(0, Infusion.GetProtectionBonus(armor, DamageType.Cold, 0.8));
        Assert.AreEqual(0, Infusion.GetProtectionBonus(armor, DamageType.Fire, 0.8));
    }

    [TestMethod]
    public void AnItemHoldsOneForGood()
    {
        var armor = CreateArmor();

        Assert.IsNull(Infusion.GetTargetError(InfusionKind.FrigidShard, armor));

        Infusion.Apply(armor, InfusionKind.FrigidShard);

        Assert.IsNotNull(Infusion.GetTargetError(InfusionKind.WorkerVenom, armor));
        Assert.IsNotNull(Infusion.GetTargetError(InfusionKind.FrigidShard, armor));
    }

    [TestMethod]
    public void OnlyNobleVenomChangesMaximumHealth()
    {
        var shirt = CreateItem(ItemType.Clothing, new() { [PropertyInt.ValidLocations] = (int)EquipMask.ChestWear });
        var armor = CreateArmor();

        Assert.IsFalse(Infusion.ChangesMaxHealth(shirt));

        Infusion.Apply(shirt, InfusionKind.NobleVenom);
        Infusion.Apply(armor, InfusionKind.WorkerVenom);

        Assert.IsTrue(Infusion.ChangesMaxHealth(shirt));
        Assert.IsFalse(Infusion.ChangesMaxHealth(armor));
    }

    [TestMethod]
    public void EachKindHasItsOwnItems()
    {
        var armor = CreateArmor();
        var ring = CreateItem(ItemType.Jewelry);
        var shirt = CreateItem(ItemType.Clothing, new() { [PropertyInt.ValidLocations] = (int)EquipMask.ChestWear });
        var gloves = CreateItem(ItemType.Clothing, new() { [PropertyInt.ValidLocations] = (int)EquipMask.HandWear });
        var acidSword = CreateWeapon(DamageType.Acid);
        var sword = CreateWeapon(DamageType.Slash);

        AssertTakes(InfusionKind.WorkerVenom, [armor], [ring, shirt, acidSword]);
        AssertTakes(InfusionKind.LancerVenom, [ring], [armor, shirt, sword]);
        AssertTakes(InfusionKind.NobleVenom, [shirt], [armor, gloves, ring]);
        AssertTakes(InfusionKind.SoldierVenom, [acidSword], [sword, armor]);
        AssertTakes(InfusionKind.RimeCore, [sword, acidSword], [CreateWeapon(DamageType.Cold), armor]);
    }

    [TestMethod]
    public void RimeCoreLeavesTrophyWeaponsRendsAndAmmunitionAlone()
    {
        var trophy = CreateWeapon(DamageType.Slash);
        trophy.SetProperty(PropertyBool.TrophyGear, true);

        var rending = CreateWeapon(DamageType.Fire);
        rending.SetProperty(PropertyInt.ImbuedEffect, (int)ImbuedEffectType.FireRending);

        var arrows = CreateWeapon(DamageType.Pierce);
        arrows.SetProperty(PropertyInt.ValidLocations, (int)EquipMask.MissileAmmo);

        AssertTakes(InfusionKind.RimeCore, [], [trophy, rending, arrows]);
    }

    [TestMethod]
    public void QuestItemsTakeNone()
    {
        var armor = CreateArmor();
        var ring = CreateItem(ItemType.Jewelry);
        var sword = CreateWeapon(DamageType.Slash);
        var acidSword = CreateWeapon(DamageType.Acid);

        foreach (var item in new[] { armor, ring, sword, acidSword })
        {
            item.Quest = "TestPickup";
        }

        AssertTakes(InfusionKind.WorkerVenom, [], [armor]);
        AssertTakes(InfusionKind.FrigidShard, [], [armor]);
        AssertTakes(InfusionKind.LancerVenom, [], [ring]);
        AssertTakes(InfusionKind.SoldierVenom, [], [acidSword]);
        AssertTakes(InfusionKind.RimeCore, [], [sword]);
    }

    [TestMethod]
    public void RimeCoreMakesTheDamageCold()
    {
        var sword = CreateWeapon(DamageType.Slash);

        Infusion.Apply(sword, InfusionKind.RimeCore);

        Assert.AreEqual(DamageType.Cold, sword.W_DamageType);
        Assert.AreEqual(0, Infusion.GetArmorPenetration(sword));
    }

    [TestMethod]
    public void WhiteFireAddsToWhatACloakAlreadyKeepsOut()
    {
        var cloak = CreateItem(ItemType.Clothing, new() { [PropertyInt.ValidLocations] = (int)EquipMask.Cloak });
        var plain = CreateItem(ItemType.Clothing, new() { [PropertyInt.ValidLocations] = (int)EquipMask.Cloak });
        cloak.GearFrigidProtectionMod = 0.5;

        AssertTakes(InfusionKind.WhiteFire, [cloak, plain], [CreateArmor(), CreateItem(ItemType.Jewelry)]);

        Infusion.Apply(cloak, InfusionKind.WhiteFire);
        Infusion.Apply(plain, InfusionKind.WhiteFire);

        Assert.AreEqual(0.6, cloak.GearFrigidProtectionMod.Value, 1e-9);
        Assert.AreEqual(0.1, plain.GearFrigidProtectionMod.Value, 1e-9);
        Assert.IsNotNull(Infusion.GetTargetError(InfusionKind.WhiteFire, cloak), "once for each cloak");
    }

    [TestMethod]
    public void OnlySoldierVenomPenetrates()
    {
        var sword = CreateWeapon(DamageType.Acid);
        Assert.AreEqual(0, Infusion.GetArmorPenetration(sword));

        Infusion.Apply(sword, InfusionKind.SoldierVenom);
        Assert.AreEqual(0.05f, Infusion.GetArmorPenetration(sword));
        Assert.AreEqual(0, Infusion.GetArmorPenetration(null));
    }

    private static void AssertTakes(InfusionKind kind, WorldObject[] takes, WorldObject[] refuses)
    {
        foreach (var item in takes)
        {
            Assert.IsNull(Infusion.GetTargetError(kind, item), $"{kind} on {item.ItemType}");
        }

        foreach (var item in refuses)
        {
            Assert.IsNotNull(Infusion.GetTargetError(kind, item), $"{kind} on {item.ItemType}");
        }
    }

    private static WorldObject CreateArmor(int wieldDifficulty = 230) =>
        CreateItem(
            ItemType.Armor,
            new() { [PropertyInt.ArmorLevel] = 100, [PropertyInt.WieldDifficulty] = wieldDifficulty }
        );

    private static WorldObject CreateWeapon(DamageType damageType) =>
        CreateItem(ItemType.MeleeWeapon, new() { [PropertyInt.DamageType] = (int)damageType });

    private static WorldObject CreateItem(ItemType itemType, Dictionary<PropertyInt, int> ints = null)
    {
        ints ??= new Dictionary<PropertyInt, int>();
        ints[PropertyInt.ItemType] = (int)itemType;

        var weenie = new Weenie
        {
            WeenieClassId = 999998,
            ClassName = "infusiontest",
            WeenieType = WeenieType.Generic,
            PropertiesInt = ints,
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "Test Item" },
        };

        return new GenericObject(weenie, new ObjectGuid(0x80000003));
    }
}
