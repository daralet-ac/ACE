using System.Collections.Generic;
using ACE.Entity.Enum;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

/// <summary>
/// Found recipes: the learned stamp, yield, the recipe gate, drops by tier, and the Recipe Book section
/// </summary>
[TestClass]
public class FoundRecipeTests
{
    private static readonly FoundRecipeInfo HomeCooking = new()
    {
        Wcid = 1052636,
        Name = "Recipe: Home Cooking",
        Skill = Skill.Cooking,
        MinTier = 1,
        MaxTier = 3,
        RecipeIds = new HashSet<uint> { 100, 101, 900 },
    };

    private static readonly FoundRecipeInfo Sweets = new()
    {
        Wcid = 1052637,
        Name = "Recipe: Sweets",
        Skill = Skill.Cooking,
        MinTier = 3,
        MaxTier = 6,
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
    public void Stamp_HoldsQualityAndTrait()
    {
        var value = FoundRecipe.Encode(63, FoundRecipeTrait.Bountiful);

        Assert.AreEqual(1063, value);
        Assert.AreEqual(new LearnedRecipe(63, FoundRecipeTrait.Bountiful), FoundRecipe.Decode(value));
        Assert.AreEqual(new LearnedRecipe(100, FoundRecipeTrait.None), FoundRecipe.Decode(FoundRecipe.Encode(250, FoundRecipeTrait.None)));
        Assert.IsNull(FoundRecipe.Decode(0));
        Assert.AreEqual("LearnedRecipe_1052636", FoundRecipe.QuestName(1052636));
    }

    [TestMethod]
    public void Yield_GrowsWithQuality_FractionRolled()
    {
        var q60 = new LearnedRecipe(60, FoundRecipeTrait.None);

        Assert.AreEqual(2u, FoundRecipe.GetYield(1, q60, 0.5));
        Assert.AreEqual(1u, FoundRecipe.GetYield(1, q60, 0.7));
        Assert.AreEqual(2u, FoundRecipe.GetYield(1, new LearnedRecipe(100, FoundRecipeTrait.None), 0.99));
        Assert.AreEqual(1u, FoundRecipe.GetYield(1, new LearnedRecipe(1, FoundRecipeTrait.None), 0.5));

        // 5 at quality 50 is 7.5: 7 or 8
        Assert.AreEqual(8u, FoundRecipe.GetYield(5, new LearnedRecipe(50, FoundRecipeTrait.None), 0.2));
        Assert.AreEqual(7u, FoundRecipe.GetYield(5, new LearnedRecipe(50, FoundRecipeTrait.None), 0.8));
    }

    [TestMethod]
    public void Bountiful_MakesOneMore()
    {
        Assert.AreEqual(2u, FoundRecipe.GetYield(1, new LearnedRecipe(60, FoundRecipeTrait.Bountiful), 0.9));
        Assert.AreEqual(1u, FoundRecipe.GetYield(1, new LearnedRecipe(60, FoundRecipeTrait.Thrifty), 0.9));
    }

    [TestMethod]
    public void RecipeList_TakesIdsAndRanges()
    {
        var ids = FoundRecipe.ParseRecipeIds("10012-10014, 10020\n10030 10031");

        CollectionAssert.AreEquivalent(new List<uint> { 10012, 10013, 10014, 10020, 10030, 10031 }, new List<uint>(ids));
        Assert.AreEqual(0, FoundRecipe.ParseRecipeIds(null).Count);
    }

    [TestMethod]
    public void Trait_IsRare()
    {
        Assert.AreEqual(FoundRecipeTrait.None, FoundRecipe.RollTrait(0.5, 2, 0.05));
        Assert.AreEqual(FoundRecipeTrait.Thrifty, FoundRecipe.RollTrait(0.01, 2, 0.05));
    }

    [TestMethod]
    public void Gate_OnlyForTaughtRecipes()
    {
        LearnedRecipe? None(uint wcid) => null;

        Assert.IsTrue(FoundRecipeRegistry.CanMake(555, None), "a recipe no found recipe teaches stays open");
        Assert.IsFalse(FoundRecipeRegistry.CanMake(100, None));
        Assert.IsFalse(FoundRecipeRegistry.CanMake(200, wcid => wcid == HomeCooking.Wcid ? new LearnedRecipe(50, FoundRecipeTrait.None) : null));
        Assert.IsTrue(FoundRecipeRegistry.CanMake(100, wcid => wcid == HomeCooking.Wcid ? new LearnedRecipe(50, FoundRecipeTrait.None) : null));
    }

    [TestMethod]
    public void SharedIngredient_OpensWithEitherBundle_BestCopyWins()
    {
        LearnedRecipe? Both(uint wcid) =>
            wcid == HomeCooking.Wcid ? new LearnedRecipe(40, FoundRecipeTrait.None) : new LearnedRecipe(90, FoundRecipeTrait.None);

        Assert.IsTrue(FoundRecipeRegistry.CanMake(900, wcid => wcid == Sweets.Wcid ? new LearnedRecipe(10, FoundRecipeTrait.None) : null));
        Assert.AreEqual(90, FoundRecipeRegistry.GetBestFor(900, Both).Value.Quality);

        // Bountiful beats a higher quality: it's worth a whole extra item
        LearnedRecipe? WithTrait(uint wcid) =>
            wcid == HomeCooking.Wcid ? new LearnedRecipe(40, FoundRecipeTrait.Bountiful) : new LearnedRecipe(90, FoundRecipeTrait.None);
        Assert.AreEqual(FoundRecipeTrait.Bountiful, FoundRecipeRegistry.GetBestFor(900, WithTrait).Value.Trait);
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
        Assert.AreEqual(HomeCooking.Wcid, FoundRecipeRegistry.RollDrop(1, _ => 0).Wcid);
        Assert.IsNull(FoundRecipeRegistry.RollDrop(7, _ => 0));

        // tier 3 holds both, in WCID order
        Assert.AreEqual(HomeCooking.Wcid, FoundRecipeRegistry.RollDrop(3, _ => 0).Wcid);
        Assert.AreEqual(Sweets.Wcid, FoundRecipeRegistry.RollDrop(3, _ => 1).Wcid);
    }

    [TestMethod]
    public void RecipeBook_ListsLearnedRecipes_AfterTheIntroduction()
    {
        var blocks = RecipeBookService.FormatLearnedBlocks(
            new List<(string, LearnedRecipe)>
            {
                ("Recipe: Home Cooking", new LearnedRecipe(63, FoundRecipeTrait.Bountiful)),
                ("Recipe: Sweets", new LearnedRecipe(12, FoundRecipeTrait.None)),
            }
        );

        Assert.AreEqual(1, blocks.Count);
        StringAssert.Contains(blocks[0], "Learned recipes");
        StringAssert.Contains(blocks[0], "Recipe: Home Cooking: quality 63, Bountiful");
        StringAssert.Contains(blocks[0], "Recipe: Sweets: quality 12");

        var texts = RecipeBookService.BuildPageTexts(Skill.Cooking, new List<string> { "Steak" }, new List<string>(), false, 2000, blocks);
        var all = string.Join("\n", texts);

        Assert.IsTrue(all.IndexOf("Cooking Recipes") < all.IndexOf("Learned recipes"));
        Assert.IsTrue(all.IndexOf("Learned recipes") < all.IndexOf("Steak"));
        Assert.AreEqual(0, RecipeBookService.FormatLearnedBlocks(new List<(string, LearnedRecipe)>()).Count);
    }
}
