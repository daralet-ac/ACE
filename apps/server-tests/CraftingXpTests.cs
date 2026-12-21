using System.Collections.Generic;
using System.Linq;
using ACE.Database.Models.World;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Server.Entity;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class CraftingXpTests
{
    private const uint CarvingTool = 9295;

    [TestMethod]
    public void OneMaterial_KeepsTheOldRate()
    {
        // Balanced Grip: one Frayed Beast Sinew
        Assert.AreEqual(1.0f, CraftingXp.GetRecipeMod(1, CarvingTool, 1, 1052616, 1), 0.001f);
    }

    [TestMethod]
    public void Mod_GrowsWithTheMaterialsUsed()
    {
        // Masterwork Armor Reinforcement: 49 Flawless Chitin (1052603)
        Assert.AreEqual(0.15f + 0.85f * 49, CraftingXp.GetRecipeMod(150, 1052566, 1, 1052603, 49), 0.001f);
    }

    [TestMethod]
    public void Hides_PayHalfAtEachStep()
    {
        // tan one Tattered Beast Hide, then use the Rough Leather
        var tan = CraftingXp.GetRecipeMod(1, 1052552, 1, 1052500, 1);
        var use = CraftingXp.GetRecipeMod(1, 1052552, 1, 1052553, 1);

        Assert.AreEqual(1.0f + CraftingXp.HandsOnly, tan + use, 0.001f);
    }

    [TestMethod]
    public void MadeItems_AreNotPaidForTwice()
    {
        // Blunt Arrowheads reshaped, and arrowheads put on shafts
        Assert.AreEqual(CraftingXp.HandsOnly, CraftingXp.GetRecipeMod(150, CarvingTool, 1, 1052195, 1), 0.001f);
        Assert.AreEqual(CraftingXp.HandsOnly, CraftingXp.GetRecipeMod(1, 1052151, 1, 9377, 1), 0.001f);
    }

    [TestMethod]
    public void BoughtReagents_CountAtTheGradesPrices_UpToTheCap()
    {
        // Lead: a 25p pot and a 10p scarab, against a 25p material
        Assert.AreEqual(0.15f + 0.85f * 1.4f, CraftingXp.GetRecipeMod(1, 1069006, 1, 691, 1), 0.001f);

        // Platinum: 40,025p is 25 materials, held to the cap
        Assert.AreEqual(
            CraftingXp.HandsOnly + CraftingXp.PartMod * CraftingXp.MaxBoughtParts,
            CraftingXp.GetRecipeMod(150, 1069006, 1, 8897, 1),
            0.001f
        );
    }

    [TestMethod]
    public void PartValue_DoublesPerGrade()
    {
        var values = new[] { 1, 25, 50, 75, 100, 125, 150, 230 }.Select(CraftingXp.GetPartValue).ToArray();

        CollectionAssert.AreEqual(new[] { 25, 50, 100, 200, 400, 800, 1600, 1600 }, values);
    }

    [TestMethod]
    public void KeptIngredients_CostNothing()
    {
        var recipe = new Recipe
        {
            Difficulty = 1,
            SuccessDestroySourceChance = 0,
            SuccessDestroySourceAmount = 1,
            SuccessDestroyTargetChance = 1,
            SuccessDestroyTargetAmount = 1,
        };

        // the material as a kept source, then as a used-up target
        Assert.AreEqual(CraftingXp.HandsOnly, CraftingXp.GetRecipeMod(recipe, 1052616, CarvingTool, true), 0.001f);
        Assert.AreEqual(1.0f, CraftingXp.GetRecipeMod(recipe, CarvingTool, 1052616, true), 0.001f);

        // a failure that keeps everything is only worth the click
        Assert.AreEqual(CraftingXp.HandsOnly, CraftingXp.GetRecipeMod(recipe, CarvingTool, 1052616, false), 0.001f);
    }

    [TestMethod]
    public void AmmoEffect_IsSharedOut_WhenAStackIsSplit()
    {
        Assert.AreEqual(500, Ammunition.GetMovedEffectUses(1000, 1000, 500));
        Assert.AreEqual(1, Ammunition.GetMovedEffectUses(1000, 1000, 1));
        Assert.AreEqual(1000, Ammunition.GetMovedEffectUses(1000, 500, 500));

        // 500 shots on 1,000 quarrels, rounded up for the part that moves
        Assert.AreEqual(1, Ammunition.GetMovedEffectUses(500, 1000, 1));
        Assert.AreEqual(500, Ammunition.GetMovedEffectUses(500, 1000, 999));
        Assert.AreEqual(0, Ammunition.GetMovedEffectUses(0, 1000, 500));
    }

    [TestMethod]
    public void AmmoEffect_CannotBeWipedBySplittingAndMerging()
    {
        var sharp = CreateArrows(0x80000010);
        var single = CreateArrows(0x80000011);
        sharp.AmmoEffect = (int)AmmoEffect.Sharpened;
        sharp.AmmoEffectUsesRemaining = 1000;

        // split one arrow off a full stack, then merge the other 999 into it
        Ammunition.MoveEffect(sharp, single, 1000, 1);
        Assert.AreEqual(1, single.AmmoEffectUsesRemaining);
        Assert.AreEqual(999, sharp.AmmoEffectUsesRemaining);

        Ammunition.MoveEffect(sharp, single, 999, 999);
        Assert.AreEqual(1000, single.AmmoEffectUsesRemaining);
        Assert.AreEqual((int)AmmoEffect.Sharpened, single.AmmoEffect);
    }

    [TestMethod]
    public void AmmoEffect_KeepsADifferentCraftOnTheTarget()
    {
        var sharp = CreateArrows(0x80000010);
        var barbed = CreateArrows(0x80000011);
        sharp.AmmoEffect = (int)AmmoEffect.Sharpened;
        sharp.AmmoEffectUsesRemaining = 400;
        barbed.AmmoEffect = (int)AmmoEffect.Barbed;
        barbed.AmmoEffectUsesRemaining = 300;

        Ammunition.MoveEffect(sharp, barbed, 400, 400);
        Assert.AreEqual((int)AmmoEffect.Barbed, barbed.AmmoEffect);
        Assert.AreEqual(300, barbed.AmmoEffectUsesRemaining);
    }

    private static Ammunition CreateArrows(uint guid)
    {
        var weenie = new ACE.Entity.Models.Weenie
        {
            WeenieClassId = 999997,
            ClassName = "craftingxptest",
            WeenieType = WeenieType.Ammunition,
            PropertiesInt = new Dictionary<PropertyInt, int> { [PropertyInt.AmmoType] = (int)AmmoType.Arrow },
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "Test Arrow" },
        };

        return new Ammunition(weenie, new ObjectGuid(guid));
    }

    [TestMethod]
    public void Shafts_KeepPayingAtAnySkill()
    {
        Assert.AreEqual(CraftingXp.ShaftMod, CraftingXp.GetRecipeMod(new Recipe { Id = 398, Difficulty = 1 }, 1, 2, true), 0.001f);
        Assert.AreEqual(180, CraftingXp.GetRecipeDifficulty(10450, 1, 180));
        Assert.AreEqual(1, CraftingXp.GetRecipeDifficulty(398, 1, 0));
        Assert.AreEqual(100, CraftingXp.GetRecipeDifficulty(10456, 100, 180));
    }

    [TestMethod]
    public void EveryTinkerMaterial_HasAMod()
    {
        foreach (var (material, skill) in Salvage.TinkeringTarget)
        {
            var mod = CraftingXp.GetTinkerMod(material);
            var isGem = skill is Skill.Spellcrafting or Skill.Jewelcrafting or Skill.Gearcrafting;

            Assert.AreEqual(isGem, mod == CraftingXp.GemTinkerMod, $"{material} ({skill}) has mod {mod}");
        }
    }
}
