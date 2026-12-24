using System.Collections.Generic;
using ACE.Entity.Enum;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

/// <summary>
/// Found recipes: the learned stamp, quality and traits, the recipe gate, drops by tier, and the Recipe Book section
/// </summary>
[TestClass]
public class FoundRecipeTests
{
    private static readonly FoundRecipeInfo HomeCooking = new()
    {
        Wcid = 1052636,
        Name = "Recipe: Home Cooking",
        Skill = Skill.Cooking,
        MinTier = 0,
        MaxTier = 2,
        RecipeIds = new HashSet<uint> { 100, 101, 900 },
    };

    private static readonly FoundRecipeInfo Sweets = new()
    {
        Wcid = 1052637,
        Name = "Recipe: Sweets",
        Skill = Skill.Cooking,
        MinTier = 2,
        MaxTier = 5,
        RecipeIds = new HashSet<uint> { 200, 900 },
    };

    [TestInitialize]
    public void Setup()
    {
        FoundRecipeRegistry.Load(new[] { HomeCooking, Sweets });
    }

    [TestCleanup]
    public void Cleanup()
    {
        // leave an empty registry, not a cleared one: a cleared one would load from the database
        FoundRecipeRegistry.Load(new FoundRecipeInfo[0]);
    }

    [TestMethod]
    public void Stamp_HoldsEachTraitsQuality()
    {
        var learned = new LearnedRecipe(63, 0, 100);
        var value = FoundRecipe.Encode(learned);

        Assert.AreEqual(FoundRecipe.StampFormat | 63 | 100 << 14, value);
        Assert.AreEqual(learned, FoundRecipe.Decode(value));
        Assert.AreEqual(new LearnedRecipe(100, 0, 0), FoundRecipe.Decode(FoundRecipe.Encode(new LearnedRecipe(250, 0, 0))));
        Assert.IsNull(FoundRecipe.Decode(0));
        Assert.AreEqual("LearnedRecipe_1052636", FoundRecipe.QuestName(1052636));

        // known with no trait yet still counts as known
        Assert.AreEqual(new LearnedRecipe(0, 0, 0), FoundRecipe.Decode(FoundRecipe.Encode(default)));
        Assert.AreEqual("no trait yet", FoundRecipe.Describe(new LearnedRecipe(0, 0, 0)));
    }

    [TestMethod]
    public void Stamp_FromBeforeTraits_StaysKnown()
    {
        // trait * 1000 + quality
        Assert.AreEqual(new LearnedRecipe(0, 0, 0), FoundRecipe.Decode(50));
        Assert.AreEqual(new LearnedRecipe(63, 0, 0), FoundRecipe.Decode(1063));
        Assert.AreEqual(new LearnedRecipe(0, 40, 0), FoundRecipe.Decode(2040));
        Assert.AreEqual(new LearnedRecipe(0, 0, 0), FoundRecipe.Decode(3090), "Enduring was never built");

        // a trait-less stamp learns its first trait
        Assert.AreEqual(new LearnedRecipe(0, 0, 30), FoundRecipe.Learn(FoundRecipe.Decode(50), FoundRecipeTrait.Deft, 30));
    }

    [TestMethod]
    public void Quality_RollIsSquared()
    {
        Assert.AreEqual(1, FoundRecipe.RollQuality(0.0));
        Assert.AreEqual(25, FoundRecipe.RollQuality(0.5));
        Assert.AreEqual(64, FoundRecipe.RollQuality(0.8));
        Assert.AreEqual(100, FoundRecipe.RollQuality(1.0));

        // P(quality > 40) = 1 - sqrt(0.4), about 37%
        Assert.AreEqual(40, FoundRecipe.RollQuality(System.Math.Sqrt(0.4)));
    }

    [TestMethod]
    public void Bands_CommonSuperiorExquisiteMasterwork()
    {
        Assert.AreEqual(FoundRecipeBand.Common, FoundRecipe.GetBand(1));
        Assert.AreEqual(FoundRecipeBand.Common, FoundRecipe.GetBand(40));
        Assert.AreEqual(FoundRecipeBand.Superior, FoundRecipe.GetBand(41));
        Assert.AreEqual(FoundRecipeBand.Superior, FoundRecipe.GetBand(70));
        Assert.AreEqual(FoundRecipeBand.Exquisite, FoundRecipe.GetBand(71));
        Assert.AreEqual(FoundRecipeBand.Exquisite, FoundRecipe.GetBand(90));
        Assert.AreEqual(FoundRecipeBand.Masterwork, FoundRecipe.GetBand(91));
        Assert.AreEqual(FoundRecipeBand.Masterwork, FoundRecipe.GetBand(100));
    }

    [TestMethod]
    public void Traits_StrengthIsHalfTheQuality()
    {
        var learned = new LearnedRecipe(60, 30, 80);

        // Bountiful 60: 30% chance of one more
        Assert.AreEqual(2u, FoundRecipe.ApplyBountiful(1, learned, 0.29));
        Assert.AreEqual(1u, FoundRecipe.ApplyBountiful(1, learned, 0.31));
        Assert.AreEqual(1u, FoundRecipe.ApplyBountiful(1, null, 0.0));

        // Thrifty 30: 15% chance an ingredient is kept
        Assert.IsTrue(FoundRecipe.SavedByThrift(learned, 0.14));
        Assert.IsFalse(FoundRecipe.SavedByThrift(learned, 0.16));
        Assert.IsFalse(FoundRecipe.SavedByThrift(new LearnedRecipe(60, 0, 0), 0.0));

        // Deft 80: removes 40% of the chance to fail
        Assert.AreEqual(0.7, FoundRecipe.ApplyDeft(0.5, learned), 1e-9);
        Assert.AreEqual(0.5, FoundRecipe.ApplyDeft(0.5, new LearnedRecipe(60, 0, 0)), 1e-9);
        Assert.AreEqual(1.0, FoundRecipe.ApplyDeft(1.0, learned), 1e-9);

        Assert.AreEqual("Bountiful 60 (30% chance of one more)", FoundRecipe.Describe(FoundRecipeTrait.Bountiful, 60));
        Assert.AreEqual("Bountiful 60, Thrifty 30, Deft 80", FoundRecipe.Describe(learned));
    }

    [TestMethod]
    public void Learning_AddsOrRaisesATrait_NeverLowers()
    {
        var first = FoundRecipe.Learn(null, FoundRecipeTrait.Thrifty, 30);
        Assert.AreEqual(new LearnedRecipe(0, 30, 0), first);

        var second = FoundRecipe.Learn(first, FoundRecipeTrait.Deft, 12);
        Assert.AreEqual(new LearnedRecipe(0, 30, 12), second);

        Assert.AreEqual(new LearnedRecipe(0, 55, 12), FoundRecipe.Learn(second, FoundRecipeTrait.Thrifty, 55));
        Assert.IsNull(FoundRecipe.Learn(second, FoundRecipeTrait.Thrifty, 30), "an equal copy teaches nothing new");
        Assert.IsNull(FoundRecipe.Learn(second, FoundRecipeTrait.Thrifty, 20), "a worse copy teaches nothing new");
        Assert.IsNull(FoundRecipe.Learn(second, FoundRecipeTrait.None, 90));
    }

    [TestMethod]
    public void RecipeList_TakesIdsAndRanges()
    {
        var ids = FoundRecipe.ParseRecipeIds("10012-10014, 10020\n10030 10031");

        CollectionAssert.AreEquivalent(new List<uint> { 10012, 10013, 10014, 10020, 10030, 10031 }, new List<uint>(ids));
        Assert.AreEqual(0, FoundRecipe.ParseRecipeIds(null).Count);
    }

    [TestMethod]
    public void Gate_OnlyForTaughtRecipes()
    {
        LearnedRecipe? None(uint wcid) => null;
        LearnedRecipe? Home(uint wcid) => wcid == HomeCooking.Wcid ? new LearnedRecipe(50, 0, 0) : null;

        Assert.IsTrue(FoundRecipeRegistry.CanMake(555, None), "a recipe no found recipe teaches stays open");
        Assert.IsFalse(FoundRecipeRegistry.CanMake(100, None));
        Assert.IsFalse(FoundRecipeRegistry.CanMake(200, Home));
        Assert.IsTrue(FoundRecipeRegistry.CanMake(100, Home));
    }

    [TestMethod]
    public void SharedIngredient_OpensWithEitherBundle_TraitsCombineByBest()
    {
        LearnedRecipe? Both(uint wcid) => wcid == HomeCooking.Wcid ? new LearnedRecipe(40, 70, 0) : new LearnedRecipe(90, 10, 5);

        Assert.IsTrue(FoundRecipeRegistry.CanMake(900, wcid => wcid == Sweets.Wcid ? new LearnedRecipe(0, 0, 10) : null));
        Assert.AreEqual(new LearnedRecipe(90, 70, 5), FoundRecipeRegistry.GetCombined(900, Both));

        // a recipe only Home Cooking teaches takes only its traits
        Assert.AreEqual(new LearnedRecipe(40, 70, 0), FoundRecipeRegistry.GetCombined(100, Both));
        Assert.IsNull(FoundRecipeRegistry.GetCombined(555, Both));
    }

    [TestMethod]
    public void Refusal_NamesTheFoundRecipes()
    {
        StringAssert.Contains(FoundRecipeRegistry.GetRefusal(100), "Recipe: Home Cooking.");
        StringAssert.Contains(FoundRecipeRegistry.GetRefusal(900), "Recipe: Home Cooking or Recipe: Sweets.");
    }

    [TestMethod]
    public void Drops_ComeFromTheTiersPool()
    {
        Assert.AreEqual(HomeCooking.Wcid, FoundRecipeRegistry.RollDrop(0, _ => 0).Wcid);
        Assert.IsNull(FoundRecipeRegistry.RollDrop(6, _ => 0));

        // tier 2 holds both, in WCID order
        Assert.AreEqual(HomeCooking.Wcid, FoundRecipeRegistry.RollDrop(2, _ => 0).Wcid);
        Assert.AreEqual(Sweets.Wcid, FoundRecipeRegistry.RollDrop(2, _ => 1).Wcid);
    }

    [TestMethod]
    public void Drops_SkipMaxTierMinusOne_ButItStillGates()
    {
        var gems = new FoundRecipeInfo
        {
            Wcid = 1052650,
            Name = "Formula: Lesser Gems of Protection",
            Skill = Skill.Alchemy,
            MinTier = 0,
            MaxTier = -1,
            RecipeIds = new HashSet<uint> { 300 },
        };

        FoundRecipeRegistry.Load(new[] { HomeCooking, gems });

        // the gems have the higher WCID, so they would come second in tier 0's pool
        Assert.AreEqual(HomeCooking.Wcid, FoundRecipeRegistry.RollDrop(0, _ => 1).Wcid);
        StringAssert.Contains(FoundRecipeRegistry.GetRefusal(300), "Formula: Lesser Gems of Protection");
    }

    [TestMethod]
    public void RecipeBook_ListsLearnedRecipes_AfterTheIntroduction()
    {
        var blocks = RecipeBookService.FormatLearnedBlocks(
            new List<(string, LearnedRecipe)>
            {
                ("Recipe: Home Cooking", new LearnedRecipe(63, 0, 20)),
                ("Recipe: Sweets", new LearnedRecipe(0, 12, 0)),
            }
        );

        Assert.AreEqual(1, blocks.Count);
        StringAssert.Contains(blocks[0], "Learned recipes");
        StringAssert.Contains(blocks[0], "Recipe: Home Cooking: Bountiful 63, Deft 20");
        StringAssert.Contains(blocks[0], "Recipe: Sweets: Thrifty 12");

        var texts = RecipeBookService.BuildPageTexts(Skill.Cooking, new List<string> { "Steak" }, new List<string>(), false, 2000, blocks);
        var all = string.Join("\n", texts);

        Assert.IsTrue(all.IndexOf("Cooking Recipes") < all.IndexOf("Learned recipes"));
        Assert.IsTrue(all.IndexOf("Learned recipes") < all.IndexOf("Steak"));
        Assert.AreEqual(0, RecipeBookService.FormatLearnedBlocks(new List<(string, LearnedRecipe)>()).Count);
    }

    [TestMethod]
    public void TraitOnly_DoesNotGate_ButGivesItsTrait()
    {
        var padding = new FoundRecipeInfo
        {
            Wcid = 1068000,
            Name = "Pattern: Armor Padding",
            Skill = Skill.Leatherworking,
            TraitOnly = true,
            RecipeIds = new HashSet<uint> { 300, 301, 100 },
        };
        FoundRecipeRegistry.Load(new[] { HomeCooking, padding });

        LearnedRecipe? None(uint wcid) => null;
        LearnedRecipe? Pad(uint wcid) => wcid == padding.Wcid ? new LearnedRecipe(0, 30, 0) : null;

        Assert.IsTrue(FoundRecipeRegistry.CanMake(300, None), "a trait-only recipe leaves its craft open");
        Assert.AreEqual(new LearnedRecipe(0, 30, 0), FoundRecipeRegistry.GetCombined(300, Pad));

        // a recipe that is also gated still needs its gate, and the refusal names only the gate
        Assert.IsFalse(FoundRecipeRegistry.CanMake(100, Pad));
        StringAssert.Contains(FoundRecipeRegistry.GetRefusal(100), "Home Cooking");
        Assert.IsFalse(FoundRecipeRegistry.GetRefusal(100).Contains("Padding"));
    }

    [TestMethod]
    public void QualityCeiling_ByDropTier()
    {
        Assert.AreEqual(30, FoundRecipe.GetQualityCeiling(0, 10));
        Assert.AreEqual(80, FoundRecipe.GetQualityCeiling(5, 10));
        Assert.AreEqual(100, FoundRecipe.GetQualityCeiling(7, 10));
        Assert.AreEqual(100, FoundRecipe.GetQualityCeiling(0, 0), "step 0 is no ceiling");

        Assert.AreEqual(30, FoundRecipe.RollQuality(1.0, 30));
        Assert.AreEqual(8, FoundRecipe.RollQuality(0.5, 30)); // 30 * 0.25 = 7.5, rounded up
        Assert.AreEqual(1, FoundRecipe.RollQuality(0.0, 30));
        Assert.AreEqual(FoundRecipe.RollQuality(0.7), FoundRecipe.RollQuality(0.7, 100));
    }
}
