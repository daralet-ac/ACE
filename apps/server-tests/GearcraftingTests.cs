using System.Collections.Generic;
using System.Linq;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Factories.Tables;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

/// <summary>
/// Gearcrafting: the skill's wiring and its gem tinkers and imbues on Sigil Trinkets (TrinketTinkering)
/// </summary>
[TestClass]
public class GearcraftingTests
{
    [TestMethod]
    public void Gearcrafting_IsSkill42_WithItsOwnSalvageKind()
    {
        Assert.AreEqual(42, (int)Skill.Gearcrafting);
        Assert.IsTrue(SkillHelper.ValidSkills.Contains(Skill.Gearcrafting));
        Assert.AreEqual(BankCategory.Gearcrafting, BankCategories.SalvageKindOf(MaterialType.Hematite));
    }

    [TestMethod]
    public void TheSevenGems_AreGearcraftings_StonesAreNot()
    {
        foreach (var gem in TrinketTinkering.TinkerGems.Concat(TrinketTinkering.ImbueGems.Keys))
        {
            Assert.AreEqual(Skill.Gearcrafting, Salvage.TinkeringTarget[gem], gem.ToString());
        }

        Assert.AreEqual(3, TrinketTinkering.TinkerGems.Length);
        Assert.AreEqual(4, TrinketTinkering.ImbueGems.Count);
        Assert.IsFalse(Salvage.TinkeringTarget.ContainsKey(MaterialType.Granite));
        Assert.IsFalse(Salvage.TinkeringTarget.ContainsKey(MaterialType.Ivory));

        // intensity and reduction tinkers were dropped; their gems are inert jewel gems again
        Assert.AreEqual(Skill.Jewelcrafting, Salvage.TinkeringTarget[MaterialType.Carnelian]);
        Assert.AreEqual(Skill.Jewelcrafting, Salvage.TinkeringTarget[MaterialType.LapisLazuli]);
    }

    [TestMethod]
    public void TheSevenGems_DropAsGems()
    {
        // loot gems roll their material from GemMaterialChance, which values only the gems it rolls
        foreach (var gem in TrinketTinkering.TinkerGems.Concat(TrinketTinkering.ImbueGems.Keys))
        {
            Assert.IsTrue(GemMaterialChance.GemValue(gem) > 0, gem.ToString());
        }
    }

    [TestMethod]
    public void RollMaterial_IsATinkerGem()
    {
        for (var i = 0; i < 50; i++)
        {
            Assert.IsTrue(TrinketTinkering.IsTrinketTinkerGem(TrinketTinkering.RollMaterial()));
        }
    }

    [TestMethod]
    public void Hematite_ShortensCooldown_DownToTheFloor()
    {
        var trinket = CreateTrinket();
        // a trinket with no effect counts as Standard: a 5 second floor
        trinket.CooldownDuration = 5.1;

        Assert.IsNull(TrinketTinkering.WhyNot(trinket, MaterialType.Hematite));
        TrinketTinkering.Apply(trinket, MaterialType.Hematite);

        Assert.AreEqual(5.0, trinket.CooldownDuration.Value, 1e-9);
        Assert.AreEqual(0.1, trinket.GetProperty(PropertyFloat.SigilTrinketTinkerCooldown).Value, 1e-9);
        Assert.IsNotNull(TrinketTinkering.WhyNot(trinket, MaterialType.Hematite));
    }

    [TestMethod]
    public void TigerEye_RaisesTriggerChanceByFive_UpToOne()
    {
        var trinket = CreateTrinket();
        trinket.SigilTrinketTriggerChance = 0.5;

        TrinketTinkering.Apply(trinket, MaterialType.TigerEye);
        Assert.AreEqual(0.55, trinket.SigilTrinketTriggerChance.Value, 1e-9);

        trinket.SigilTrinketTriggerChance = 0.98;
        TrinketTinkering.Apply(trinket, MaterialType.TigerEye);
        Assert.AreEqual(1.0, trinket.SigilTrinketTriggerChance.Value, 1e-9);
        Assert.IsNotNull(TrinketTinkering.WhyNot(trinket, MaterialType.TigerEye));
    }

    [TestMethod]
    public void Bloodstone_TakesTenPercentOfTheCurrentReservation()
    {
        var trinket = CreateTrinket();
        trinket.SigilTrinketManaReserved = 0.2;
        trinket.SigilTrinketHealthReserved = 0.1;

        TrinketTinkering.Apply(trinket, MaterialType.Bloodstone);
        TrinketTinkering.Apply(trinket, MaterialType.Bloodstone);

        Assert.AreEqual(0.2 * 0.9 * 0.9, trinket.SigilTrinketManaReserved.Value, 1e-9);
        Assert.AreEqual(0.1 * 0.9 * 0.9, trinket.SigilTrinketHealthReserved.Value, 1e-9);
        Assert.IsNull(trinket.SigilTrinketStaminaReserved);
    }

    [TestMethod]
    public void Bloodstone_NeedsAReservedVital_OtherGemsAreRefused()
    {
        var trinket = CreateTrinket();

        Assert.IsNotNull(TrinketTinkering.WhyNot(trinket, MaterialType.Bloodstone));
        Assert.IsNotNull(TrinketTinkering.WhyNot(trinket, MaterialType.Carnelian));
        Assert.IsFalse(TrinketTinkering.IsTrinketMaterial(MaterialType.LapisLazuli));
    }

    [TestMethod]
    public void Imbues_OnePerTrinket()
    {
        var trinket = CreateTrinket();

        Assert.IsNull(TrinketTinkering.WhyNot(trinket, MaterialType.Sapphire));
        TrinketTinkering.Apply(trinket, MaterialType.Sapphire);

        Assert.AreEqual(SigilTrinketImbue.Echo, TrinketTinkering.GetImbue(trinket));
        Assert.IsTrue(TrinketTinkering.HasImbue(trinket, SigilTrinketImbue.Echo));
        Assert.IsFalse(TrinketTinkering.HasImbue(trinket, SigilTrinketImbue.Siphon));
        Assert.IsNotNull(TrinketTinkering.WhyNot(trinket, MaterialType.Ruby));

        Assert.AreEqual(SigilTrinketImbue.Siphon, TrinketTinkering.ImbueGems[MaterialType.Ruby]);
        Assert.AreEqual(SigilTrinketImbue.Lingering, TrinketTinkering.ImbueGems[MaterialType.Amber]);
        Assert.AreEqual(SigilTrinketImbue.Desperation, TrinketTinkering.ImbueGems[MaterialType.Diamond]);
    }

    [TestMethod]
    public void EffectiveTriggerChance_IsTheRolledChance_WithoutDesperation()
    {
        var trinket = CreateTrinket();
        trinket.SigilTrinketTriggerChance = 0.4;

        Assert.AreEqual(0.4, TrinketTinkering.EffectiveTriggerChance(trinket, null), 1e-9);

        // Desperation needs a wearer whose health is low; with none it changes nothing
        TrinketTinkering.Apply(trinket, MaterialType.Diamond);
        Assert.AreEqual(0.4, TrinketTinkering.EffectiveTriggerChance(trinket, null), 1e-9);
    }

    [TestMethod]
    public void Revert_PutsEveryStatBack_AndTakesTheImbue()
    {
        var trinket = CreateTrinket();
        trinket.CooldownDuration = 15;
        trinket.SigilTrinketTriggerChance = 0.5;
        trinket.SigilTrinketManaReserved = 0.2;
        trinket.SigilTrinketIntensity = 0.4;
        trinket.SigilTrinketReductionAmount = 0.3;

        foreach (var gem in TrinketTinkering.TinkerGems)
        {
            TrinketTinkering.Apply(trinket, gem);
        }
        TrinketTinkering.Apply(trinket, MaterialType.Amber);

        TrinketTinkering.Revert(trinket);

        Assert.AreEqual(15, trinket.CooldownDuration.Value, 1e-9);
        Assert.AreEqual(0.5, trinket.SigilTrinketTriggerChance.Value, 1e-9);
        Assert.AreEqual(0.2, trinket.SigilTrinketManaReserved.Value, 1e-9);
        Assert.AreEqual(0.4, trinket.SigilTrinketIntensity.Value, 1e-9);
        Assert.AreEqual(0.3, trinket.SigilTrinketReductionAmount.Value, 1e-9);
        Assert.AreEqual(SigilTrinketImbue.None, TrinketTinkering.GetImbue(trinket));
        Assert.IsNull(trinket.GetProperty(PropertyFloat.SigilTrinketTinkerReservedMultiplier));
    }

    [TestMethod]
    public void RemoveThenRestore_LeavesTinkeredStatsAlone()
    {
        var trinket = CreateTrinket();
        trinket.CooldownDuration = 12;
        trinket.SigilTrinketTriggerChance = 0.6;
        trinket.SigilTrinketStaminaReserved = 0.15;

        TrinketTinkering.Apply(trinket, MaterialType.Hematite);
        TrinketTinkering.Apply(trinket, MaterialType.TigerEye);
        TrinketTinkering.Apply(trinket, MaterialType.Bloodstone);

        TrinketTinkering.RemoveTinkerParts(trinket);
        Assert.AreEqual(12, trinket.CooldownDuration.Value, 1e-9);
        Assert.AreEqual(0.6, trinket.SigilTrinketTriggerChance.Value, 1e-9);
        Assert.AreEqual(0.15, trinket.SigilTrinketStaminaReserved.Value, 1e-9);

        TrinketTinkering.RestoreTinkerParts(trinket);
        Assert.AreEqual(12 * 0.96, trinket.CooldownDuration.Value, 1e-9);
        Assert.AreEqual(0.65, trinket.SigilTrinketTriggerChance.Value, 1e-9);
        Assert.AreEqual(0.15 * 0.9, trinket.SigilTrinketStaminaReserved.Value, 1e-9);
    }

    [TestMethod]
    public void TierFromRequiredLevel_InvertsTheLevelTable()
    {
        Assert.AreEqual(1, TrinketTinkering.TierFromRequiredLevel(1));
        Assert.AreEqual(3, TrinketTinkering.TierFromRequiredLevel(20));
        Assert.AreEqual(7, TrinketTinkering.TierFromRequiredLevel(75));
        Assert.AreEqual(8, TrinketTinkering.TierFromRequiredLevel(100));
    }

    [TestMethod]
    public void MigrateGearcrafting_GivesLootTrinketsWorkmanshipAndAGem()
    {
        var loot = CreateTrinket();
        loot.WieldRequirements2 = WieldRequirement.Level;
        loot.WieldDifficulty2 = 50;
        TrinketTinkering.MigrateGearcrafting(loot);
        Assert.IsTrue(loot.ItemWorkmanship is >= 5 and <= 7, $"tier 6 rolled {loot.ItemWorkmanship}");
        Assert.IsTrue(TrinketTinkering.IsTrinketTinkerGem(loot.MaterialType), $"material {loot.MaterialType}");

        // a trinket that already has its workmanship still gets a material
        var newer = CreateTrinket();
        newer.WieldRequirements2 = WieldRequirement.Level;
        newer.WieldDifficulty2 = 50;
        newer.ItemWorkmanship = 3;
        TrinketTinkering.MigrateGearcrafting(newer);
        Assert.AreEqual(3, newer.ItemWorkmanship);
        Assert.IsTrue(TrinketTinkering.IsTrinketTinkerGem(newer.MaterialType));

        var vendor = CreateTrinket();
        TrinketTinkering.MigrateGearcrafting(vendor);
        Assert.IsNull(vendor.ItemWorkmanship);
        Assert.IsNull(vendor.MaterialType);
    }

    private static SigilTrinket CreateTrinket()
    {
        var weenie = new Weenie
        {
            WeenieClassId = 999998,
            ClassName = "gearcraftingtest",
            WeenieType = WeenieType.SigilTrinket,
            PropertiesInt = new Dictionary<PropertyInt, int> { [PropertyInt.ItemType] = (int)ItemType.Jewelry },
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "Test Trinket" },
        };

        return new SigilTrinket(weenie, new ObjectGuid(0x80000002));
    }
}
