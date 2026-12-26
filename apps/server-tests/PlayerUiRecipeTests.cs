using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using ACE.Entity.Enum;
using ACE.Server.Entity.PlayerUi;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

/// <summary>
/// The Recipe Books as data for the plugin's Recipes window (PlayerUiRecipeData).
/// </summary>
[TestClass]
public class PlayerUiRecipeTests
{
    private const uint Weaving = (uint)Skill.Weaving;

    private static readonly Dictionary<uint, string> Names = new()
    {
        [1052565] = "Furrier's Kit",
        [1052557] = "Coarse Fur",
        [1052558] = "Fur",
        [1052561] = "Woven Bandage",
        [1052562] = "Superior Woven Bandage",
        [628] = "Crude Healing Kit",
        [631] = "Plain Healing Kit",
        [1052900] = "Bolt of Silk",
        [1052901] = "Silk Thread",
    };

    private static string Name(uint wcid) => Names.TryGetValue(wcid, out var name) ? name : $"Item {wcid}";

    private static RecipeBookService.RecipeInfo Recipe(uint id, uint skill, uint difficulty, uint result, uint source, uint target)
    {
        return new RecipeBookService.RecipeInfo(id, skill, difficulty, result, 1, "", [new RecipeBookService.RecipeRow(source, target)]);
    }

    private static PlayerUiRecipeBook Build(List<RecipeBookService.RecipeInfo> recipes, params FoundRecipeInfo[] found)
    {
        return PlayerUiRecipeData.Build(
            5,
            Skill.Weaving,
            recipes,
            recipes.Select(r => r.Id).ToHashSet(),
            [],
            found,
            Name,
            _ => null,
            wcid => new PlayerUiRecipeData.ItemIcon(0x06000000 + wcid % 100, 0, 0)
        );
    }

    [TestMethod]
    public void TiersAreStepsOfOneEntryAndNameEachItemOnce()
    {
        var book = Build(
            [
                Recipe(10021, Weaving, 50, 1052562, 1052558, 1052565) with { SourceAmount = 10 },
                Recipe(10020, Weaving, 1, 1052561, 1052557, 1052565) with { SourceAmount = 5 },
            ],
            new FoundRecipeInfo { Wcid = 1052764, Name = "Pattern: Woven Bandage", Skill = Skill.Weaving, RecipeIds = [10020, 10021], TraitOnly = true }
        );

        var entry = book.Recipes.Single();
        Assert.AreEqual("Woven Bandage", entry.Name);
        Assert.IsFalse(entry.Apply);
        CollectionAssert.AreEqual(new int?[] { 0, 2 }, entry.Steps.Select(s => s.Tier).ToList());
        CollectionAssert.AreEqual(new uint?[] { 1, 50 }, entry.Steps.Select(s => s.Difficulty).ToList());
        CollectionAssert.AreEqual(new uint?[] { 5, 10 }, entry.Steps.Select(s => s.SourceAmount).ToList());
        Assert.IsTrue(entry.Steps.All(s => s.Skill == null && s.Found.Single() == 1052764));

        // the kit is one item, both steps pointing at it: 2 furs, the kit and 2 bandages
        Assert.AreEqual(entry.Steps[0].Target, entry.Steps[1].Target);
        Assert.AreEqual("Furrier's Kit", book.Items[entry.Steps[0].Target].Name);
        Assert.AreEqual("Superior Woven Bandage", book.Items[entry.Steps[1].Result.Value].Name);
        Assert.AreEqual(5, book.Items.Count);
        CollectionAssert.AreEqual(new uint[] { 1052558 }, book.Items[entry.Steps[1].Source].Wcids);
    }

    [TestMethod]
    public void RecipesWithNoResultSayWhatTheyDo()
    {
        RecipeBookService.RecipeInfo Bind(uint id, uint bandage, string name, uint kit)
        {
            return Recipe(id, 0, 0, 0, bandage, kit) with { SuccessMessage = $"You bind the {name} into the kit." };
        }

        var book = Build([Bind(10024, 1052561, "Woven Bandage", 628), Bind(10025, 1052562, "Superior Woven Bandage", 631)]);

        var entry = book.Recipes.Single();
        Assert.IsTrue(entry.Apply);
        Assert.AreEqual("You bind the Woven Bandage into the kit.", entry.Effect);
        Assert.IsTrue(entry.Steps.All(s => s.Result == null && s.Difficulty == null && s.Found == null));
    }

    [TestMethod]
    public void RecipesTaughtByDifferentFoundRecipesStayApart()
    {
        // the same thing made two ways at the same difficulty, one of them locked
        var book = Build(
            [
                Recipe(1, Weaving, 20, 1052900, 1052901, 1052565),
                Recipe(2, Weaving, 20, 1052900, 1052557, 1052565),
            ],
            new FoundRecipeInfo { Wcid = 7, Name = "Pattern: Silk", Skill = Skill.Weaving, RecipeIds = [2] }
        );

        var steps = book.Recipes.SelectMany(r => r.Steps).ToList();
        Assert.AreEqual(2, steps.Count);
        Assert.IsNull(steps[0].Found);
        CollectionAssert.AreEqual(new uint[] { 7 }, steps[1].Found);
    }

    [TestMethod]
    public void FoundRecipesAreTheSkillsOwnAndAnyThatTeachItsRecipes()
    {
        var book = Build(
            [Recipe(1, Weaving, 20, 1052900, 1052901, 1052565)],
            new FoundRecipeInfo { Wcid = 7, Name = "Pattern: Silk", Skill = Skill.Weaving, RecipeIds = [99] },
            new FoundRecipeInfo { Wcid = 8, Name = "Formula: Silk", Skill = Skill.Alchemy, RecipeIds = [1], MaxTier = -1 },
            new FoundRecipeInfo { Wcid = 9, Name = "Recipe: Pie", Skill = Skill.Cooking, RecipeIds = [98] }
        );

        CollectionAssert.AreEqual(new uint[] { 8, 7 }, book.Found.Select(f => f.Wcid).ToList());
        Assert.AreEqual((int)Skill.Alchemy, book.Found[0].Skill);
        Assert.IsFalse(book.Found[0].Drops, "one with MaxTier -1 never drops");
        Assert.IsNull(book.Found[1].Skill);
    }

    [TestMethod]
    public void EveryTradeSkillWithARecipeBookNameIsAskable()
    {
        CollectionAssert.AreEqual(
            PlayerUiRecipeData.TradeSkills.Select(RecipeBookService.GetSkillName).Order().ToList(),
            PlayerUiRecipeData.TradeSkills.Select(RecipeBookService.GetSkillName).ToList(),
            "the window lists them by name"
        );
    }

    /// <summary>The names the plugin's RecipesInfo and RecipeBookInfo read (Feed/ in daralet-toolkit).</summary>
    [TestMethod]
    public void JsonHasTheNamesThePluginReads()
    {
        var recipes = new PlayerUiRecipes(5, [new PlayerUiRecipeSkill(26, "Weaving", 120, "Trained")], [new PlayerUiLearnedRecipe(7, 60, 0, 12)]);

        Assert.AreEqual(
            "{\"version\":5,\"skills\":[{\"skill\":26,\"name\":\"Weaving\",\"level\":120,\"training\":\"Trained\"}],"
                + "\"learned\":[{\"wcid\":7,\"bountiful\":60,\"thrifty\":0,\"deft\":12}]}",
            PlayerUiProtocol.BuildMessages("recipes", recipes, omitNulls: true).JoinedJson()
        );

        var book = new PlayerUiRecipeBook(
            5,
            26,
            null,
            [new PlayerUiRecipe("Silk", false, null, [new PlayerUiRecipeStep(1, null, null, 20, null, 0, 3, 1, null, 2, 2, [7])])],
            [new PlayerUiRecipeItem("Thread", 1, 2, null, [4])],
            [new PlayerUiFoundRecipe(7, "Pattern: Silk", 3, null, true, true)],
            ["Tinkering"]
        );

        Assert.AreEqual(
            "{\"version\":5,\"skill\":26,\"recipes\":[{\"name\":\"Silk\",\"apply\":false,\"steps\":[{\"id\":1,\"difficulty\":20,"
                + "\"source\":0,\"sourceAmount\":3,\"target\":1,\"result\":2,\"makes\":2,\"found\":[7]}]}],"
                + "\"items\":[{\"name\":\"Thread\",\"icon\":1,\"underlay\":2,\"wcids\":[4]}],"
                + "\"found\":[{\"wcid\":7,\"name\":\"Pattern: Silk\",\"icon\":3,\"traitOnly\":true,\"drops\":true}],"
                + "\"tinkering\":[\"Tinkering\"]}",
            PlayerUiProtocol.BuildMessages("recipebook", book, omitNulls: true).JoinedJson()
        );

        // it's sent gzipped, in {"gz":...}
        var packed = JsonDocument.Parse(PlayerUiProtocol.BuildPackedMessages("recipebook", book).JoinedJson());
        using var gzip = new GZipStream(new MemoryStream(packed.RootElement.GetProperty("gz").GetBytesFromBase64()), CompressionMode.Decompress);
        using var reader = new StreamReader(gzip);
        Assert.AreEqual(PlayerUiProtocol.BuildMessages("recipebook", book, omitNulls: true).JoinedJson(), reader.ReadToEnd());
    }
}
