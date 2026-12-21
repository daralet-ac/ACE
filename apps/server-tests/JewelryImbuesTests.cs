using System.Collections.Generic;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

/// <summary>
/// The Jewelcrafting imbues on rings, bracelets and necklaces (JewelryImbues)
/// </summary>
[TestClass]
public class JewelryImbuesTests
{
    [TestMethod]
    [DataRow(MaterialType.BlackOpal, JewelryImbue.Resonance, "imbuing it with Resonance")]
    [DataRow(MaterialType.FireOpal, JewelryImbue.Afterglow, "imbuing it with Afterglow")]
    [DataRow(MaterialType.Sunstone, JewelryImbue.SecondWind, "imbuing it with Second Wind")]
    [DataRow(MaterialType.Tourmaline, JewelryImbue.DeepWell, "imbuing it with Deep Well")]
    public void EachGem_GivesItsOwnImbue_AndNoCombatImbue(MaterialType gem, JewelryImbue imbue, string text)
    {
        var ring = CreateRing();

        Assert.AreEqual(text, JewelryImbues.Apply(ring, gem));
        Assert.IsTrue(JewelryImbues.HasImbue(ring, imbue));
        Assert.AreEqual(ImbuedEffectType.Undef, ring.ImbuedEffect);
        Assert.IsTrue(ring.GetProperty(PropertyBool.AttuneOnEquip));
        Assert.IsNotNull(ring.IconUnderlayId);
        Assert.AreNotEqual("", JewelryImbues.GetDescription(imbue));
    }

    [TestMethod]
    public void RendingGems_AreNotJewelryImbues()
    {
        Assert.IsFalse(JewelryImbues.IsJewelryImbueGem(MaterialType.Aquamarine));
        Assert.IsFalse(JewelryImbues.IsJewelryImbueGem(null));
        Assert.AreEqual("", JewelryImbues.Apply(CreateRing(), MaterialType.Jet));
    }

    [TestMethod]
    public void Untinkering_TakesTheImbue()
    {
        var ring = CreateRing();
        JewelryImbues.Apply(ring, MaterialType.Sunstone);

        Salvage.RevertTinkeredStats(ring);

        Assert.AreEqual(JewelryImbue.None, JewelryImbues.GetImbue(ring));
        Assert.IsNull(ring.IconUnderlayId);
    }

    [TestMethod]
    public void OldGemStacks_CanBeUsedOnJewelry()
    {
        // the target types Sunstone and Tourmaline stacks were saved with
        Assert.IsTrue(CreateGem(MaterialType.Sunstone, 387).TargetType.Value.HasFlag(ItemType.Jewelry));
        Assert.IsTrue(CreateGem(MaterialType.Tourmaline, 32898).TargetType.Value.HasFlag(ItemType.Jewelry));
        Assert.IsFalse(CreateGem(MaterialType.Jet, 33155).TargetType.Value.HasFlag(ItemType.Jewelry));
    }

    [TestMethod]
    public void Resonance_MakesAJewelAQuarterStronger()
    {
        // a quality 6 ring jewel: +16, or +20 with Resonance
        Assert.AreEqual(16, JewelryImbues.GetAttributeBonus((1.0f, 6)));
        Assert.AreEqual(20, JewelryImbues.GetAttributeBonus(JewelryImbues.AddResonance((1.0f, 6), 6)));

        // quality 4 gives 17.5, rounded up
        Assert.AreEqual(18, JewelryImbues.GetAttributeBonus(JewelryImbues.AddResonance((1.0f, 4), 4)));
    }

    [TestMethod]
    public void Resonance_RaisesTheBaseOnce_AndOnlyItsOwnQuality()
    {
        // two pieces with the same effect, quality 4 and 8, the first one resonant
        var one = JewelryImbues.AddResonance((1.0f, 12), 4);
        Assert.AreEqual(1.25f, one.BaseScale, 1e-6f);
        Assert.AreEqual(13f, one.Rating, 1e-6f);

        // both resonant: the base isn't raised twice
        var both = JewelryImbues.AddResonance(one, 8);
        Assert.AreEqual(1.25f, both.BaseScale, 1e-6f);
        Assert.AreEqual(15f, both.Rating, 1e-6f);

        // a resonant piece without this effect changes nothing
        Assert.AreEqual((1.0f, 12f), JewelryImbues.AddResonance((1.0f, 12), 0));
    }

    [TestMethod]
    public void Restore_NeedsALowVital_AndTheCooldown()
    {
        Assert.IsTrue(JewelryImbues.ShouldRestore(24, 100, now: 1000, readyAt: null));
        Assert.IsTrue(JewelryImbues.ShouldRestore(0, 100, now: 1000, readyAt: 1000));
        Assert.IsFalse(JewelryImbues.ShouldRestore(25, 100, now: 1000, readyAt: null));
        Assert.IsFalse(JewelryImbues.ShouldRestore(24, 100, now: 1000, readyAt: 1001));
        Assert.IsFalse(JewelryImbues.ShouldRestore(0, 0, now: 1000, readyAt: null));
    }

    [TestMethod]
    [DataRow(1053937u, 32, 6511u, true)] // Gristly Steak
    [DataRow(1060000u, 32, 6511u, true)] // with a long essence
    [DataRow(1053957u, 128, 6681u, true)] // Mana Draught
    [DataRow(1063600u, 32, 0u, false)] // with a Sudden essence: instant, with a cooldown
    [DataRow(258u, 32, 0u, false)] // an apple
    public void Afterglow_CountsOnlyTheHourLongFoodsAndPotions(uint wcid, int itemType, uint spell2, bool expected)
    {
        var weenie = new Weenie
        {
            WeenieClassId = wcid,
            ClassName = "jewelryimbuestestfood",
            WeenieType = WeenieType.Food,
            PropertiesInt = new Dictionary<PropertyInt, int> { [PropertyInt.ItemType] = itemType },
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "Test Food" },
        };

        if (spell2 != 0)
        {
            weenie.PropertiesDID = new Dictionary<PropertyDataId, uint> { [PropertyDataId.Spell2] = spell2 };
        }

        Assert.AreEqual(expected, new Food(weenie, new ObjectGuid(0x80000002)).IsLongBuffConsumable);
    }

    [TestMethod]
    public void JewelryTinks_AddTwoPercentWard_AndTheirModifiers()
    {
        var ring = CreateRing(wardLevel: 100);

        StringAssert.Contains(TinkerEffects.TinkerJewelry(ring, MaterialType.Carnelian), "Ward Level by 2");
        TinkerEffects.TinkerJewelry(ring, MaterialType.Carnelian);
        Assert.AreEqual(104, ring.WardLevel);
        Assert.AreEqual(0.0025, ring.ArmorAttackMod.Value, 1e-9);

        TinkerEffects.TinkerJewelry(ring, MaterialType.LapisLazuli);
        Assert.AreEqual(0.00125, ring.ArmorWarMagicMod.Value, 1e-9);
        Assert.AreEqual(0.00125, ring.ArmorLifeMagicMod.Value, 1e-9);

        TinkerEffects.TinkerJewelry(ring, MaterialType.Onyx);
        Assert.AreEqual(0.00125, ring.ArmorPhysicalDefMod.Value, 1e-9);
        Assert.AreEqual(0.00125, ring.ArmorMagicDefMod.Value, 1e-9);

        TinkerEffects.TinkerJewelry(ring, MaterialType.Citrine);
        Assert.AreEqual(0.00125, ring.ArmorHealthRegenMod.Value, 1e-9);
        Assert.AreEqual(0.00125, ring.ArmorStaminaRegenMod.Value, 1e-9);
        Assert.AreEqual(0.00125, ring.ArmorManaRegenMod.Value, 1e-9);

        StringAssert.Contains(TinkerEffects.TinkerJewelry(ring, MaterialType.Moonstone), "Mana Conversion modifier");
        Assert.AreEqual(0.00125, ring.ManaConversionMod.Value, 1e-9);

        // the ward share is of the untinkered ward, at least 1
        Assert.AreEqual(112, ring.WardLevel);
        Assert.IsTrue(TinkerEffects.IsJewelryGem(MaterialType.Onyx));
        Assert.IsFalse(TinkerEffects.IsJewelryGem(MaterialType.WhiteJade));
        Assert.AreEqual(Skill.Jewelcrafting, Salvage.TinkeringTarget[MaterialType.Citrine]);
    }

    [TestMethod]
    public void Untinkering_TakesTheJewelryTinksOff()
    {
        var ring = CreateRing(wardLevel: 100);
        ring.BaseWard = 100;

        TinkerEffects.TinkerJewelry(ring, MaterialType.Onyx);
        TinkerEffects.TinkerJewelry(ring, MaterialType.Citrine);
        TinkerEffects.TinkerJewelry(ring, MaterialType.Moonstone);
        Salvage.RevertTinkeredStats(ring);

        Assert.AreEqual(100, ring.WardLevel);
        Assert.IsNull(ring.ArmorPhysicalDefMod);
        Assert.IsNull(ring.ArmorManaRegenMod);
        Assert.IsNull(ring.ManaConversionMod);
    }

    private static WorldObject CreateRing(int? wardLevel = null)
    {
        var weenie = CreateWeenie(ItemType.Jewelry, WeenieType.Generic);

        if (wardLevel != null)
        {
            weenie.PropertiesInt[PropertyInt.WardLevel] = wardLevel.Value;
        }

        return new GenericObject(weenie, new ObjectGuid(0x80000001));
    }

    private static Salvage CreateGem(MaterialType material, int targetType)
    {
        var weenie = CreateWeenie(ItemType.TinkeringMaterial, WeenieType.Salvage);
        weenie.PropertiesInt[PropertyInt.MaterialType] = (int)material;
        weenie.PropertiesInt[PropertyInt.TargetType] = targetType;

        return new Salvage(weenie, new ObjectGuid(0x80000003));
    }

    private static Weenie CreateWeenie(ItemType itemType, WeenieType weenieType)
    {
        return new Weenie
        {
            WeenieClassId = 999999,
            ClassName = "jewelryimbuestest",
            WeenieType = weenieType,
            PropertiesInt = new Dictionary<PropertyInt, int> { [PropertyInt.ItemType] = (int)itemType },
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "Test Item" },
        };
    }
}
