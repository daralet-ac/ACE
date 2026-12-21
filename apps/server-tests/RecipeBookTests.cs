using System.Collections.Generic;
using System.Linq;
using ACE.Entity.Enum;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class RecipeBookTests
{
    private static readonly Dictionary<uint, string> Names = new()
    {
        [5795] = "Pepper",
        [1053940] = "Monster Steaks (Bundle)",
        [1053942] = "Pepper Steak",
        [1052552] = "Tanning Kit",
        [1052500] = "Tattered Beast Hide",
        [1052553] = "Rough Leather",
        [2037004] = "Frigid Shard",
        [35] = "Chainmail Basinet",
        [36] = "Leather Bracers",
        [37] = "Scalemail Bracers",
        [38] = "Studded Leather Bracers",
        [25637] = "Leather Bracers",
        [1654] = "Verdalim Plant",
        [1655] = "Crushed Verdalim Plant",
        [4751] = "Mortar and Pestle",
        [1052565] = "Furrier's Kit",
        [1052557] = "Coarse Fur",
        [1052558] = "Fur",
        [1052559] = "Thick Fur",
        [1052560] = "Lustrous Fur",
        [1052561] = "Woven Bandage",
        [1052562] = "Superior Woven Bandage",
        [1052563] = "Exquisite Woven Bandage",
        [1052564] = "Masterwork Woven Bandage",
        [1052580] = "Arcane Weave",
        [1052581] = "Superior Arcane Weave",
        [628] = "Crude Healing Kit",
        [629] = "Crude Stamina Kit",
        [630] = "Crude Mana Kit",
        [631] = "Plain Healing Kit",
        [632] = "Plain Stamina Kit",
        [633] = "Plain Mana Kit",
        [634] = "Good Healing Kit",
        [635] = "Good Stamina Kit",
        [636] = "Good Mana Kit",
        [1059040] = "Salvage Wk1",
        [1059042] = "Salvage Wk3",
        [1059043] = "Salvage Wk4",
        [1059044] = "Salvage Wk5",
        [1059080] = "Salvage Wk1",
        [1059083] = "Salvage Wk4",
    };

    private static readonly Dictionary<uint, RecipeBookService.SalvageInfo> SalvageStacks = new()
    {
        [1059040] = new("Linen", 1),
        [1059042] = new("Linen", 3),
        [1059043] = new("Linen", 4),
        [1059044] = new("Linen", 5),
        [1059080] = new("Wool", 1),
        [1059083] = new("Wool", 4),
    };

    private static RecipeBookService.SalvageInfo SalvageOf(uint wcid)
    {
        return SalvageStacks.TryGetValue(wcid, out var info) ? info : null;
    }

    private static string Name(uint wcid)
    {
        return Names.TryGetValue(wcid, out var name) ? name : $"Item {wcid}";
    }

    private static RecipeBookService.RecipeInfo Recipe(
        uint id,
        uint skill,
        uint difficulty,
        uint result,
        params (uint Source, uint Target)[] rows
    )
    {
        return new RecipeBookService.RecipeInfo(
            id,
            skill,
            difficulty,
            result,
            1,
            "",
            rows.Select(r => new RecipeBookService.RecipeRow(r.Source, r.Target)).ToList()
        );
    }

    [TestMethod]
    public void ParseRecipeIds_ReadsIdsAndRanges()
    {
        var ids = RecipeBookService.ParseRecipeIds("1654-1656, 10012;10028 junk 5-3");

        CollectionAssert.AreEquivalent(new uint[] { 1654, 1655, 1656, 10012, 10028 }, ids.ToList());
        Assert.AreEqual(0, RecipeBookService.ParseRecipeIds(null).Count);
    }

    [TestMethod]
    public void IsListed_KeepsDaraletRecipesForTheBooksSkill()
    {
        var none = new HashSet<uint>();

        var steak = Recipe(1053942, (uint)Skill.Cooking, 30, 1053942, (5795, 1053940));
        var retailCooking = Recipe(500, (uint)Skill.Cooking, 50, 600, (700, 800));
        var otherSkill = Recipe(1053942, (uint)Skill.Alchemy, 30, 1053942, (5795, 1053940));

        Assert.IsTrue(RecipeBookService.IsListed(steak, Skill.Cooking, none, none));
        Assert.IsFalse(RecipeBookService.IsListed(retailCooking, Skill.Cooking, none, none));
        Assert.IsFalse(RecipeBookService.IsListed(otherSkill, Skill.Cooking, none, none));

        // a Daralet target alone is enough (trophy essence onto a draught, no result item)
        var noResult = Recipe(10404, (uint)Skill.Alchemy, 0, 0, (700, 1053957));
        Assert.IsTrue(RecipeBookService.IsListed(noResult, Skill.Alchemy, none, none));
    }

    [TestMethod]
    public void IsListed_IncludeAndExcludeListsWin()
    {
        var none = new HashSet<uint>();

        // a retail dye recipe, and a hide recipe with no skill
        var dye = Recipe(1654, (uint)Skill.Alchemy, 50, 1655, (4751, 1654));
        var hide = Recipe(10012, 0, 0, 1052553, (1052552, 1052500));

        Assert.IsTrue(RecipeBookService.IsListed(dye, Skill.Alchemy, new HashSet<uint> { 1654 }, none));
        Assert.IsTrue(RecipeBookService.IsListed(hide, Skill.Leatherworking, new HashSet<uint> { 10012 }, none));
        Assert.IsFalse(RecipeBookService.IsListed(hide, Skill.Leatherworking, none, none));

        var steak = Recipe(1053942, (uint)Skill.Cooking, 30, 1053942, (5795, 1053940));
        Assert.IsFalse(RecipeBookService.IsListed(steak, Skill.Cooking, none, new HashSet<uint> { 1053942 }));
    }

    [TestMethod]
    public void FormatNameList_ShortensLongListsAndMergesSameNames()
    {
        Assert.AreEqual("Pepper", RecipeBookService.FormatNameList(new uint[] { 5795, 5795 }, Name));
        Assert.AreEqual("Pepper or Tanning Kit", RecipeBookService.FormatNameList(new uint[] { 5795, 1052552 }, Name));

        // 36 and 25637 are both "Leather Bracers"
        Assert.AreEqual(
            "Chainmail Basinet, Leather Bracers or Scalemail Bracers",
            RecipeBookService.FormatNameList(new uint[] { 35, 36, 25637, 37 }, Name)
        );

        Assert.AreEqual(
            "any of 4 items (e.g. Chainmail Basinet, Leather Bracers, Scalemail Bracers)",
            RecipeBookService.FormatNameList(new uint[] { 35, 36, 37, 38 }, Name)
        );
    }

    [TestMethod]
    public void FormatEntry_ShowsResultSkillAndMaterials()
    {
        var steak = Recipe(1053942, (uint)Skill.Cooking, 30, 1053942, (5795, 1053940));
        Assert.AreEqual(
            "PEPPER STEAK\nSkill 30\nPepper on Monster Steaks (Bundle)",
            RecipeBookService.FormatEntry(steak, "Pepper Steak", Skill.Cooking, Name)
        );

        var hide = Recipe(10012, 0, 0, 1052553, (1052552, 1052500));
        Assert.AreEqual(
            "ROUGH LEATHER\nNo skill needed\nTanning Kit on Tattered Beast Hide",
            RecipeBookService.FormatEntry(hide, "Rough Leather", Skill.Leatherworking, Name)
        );

        // a recipe that uses up several of the target says how many
        var patch = Recipe(10016, (uint)Skill.Leatherworking, 1, 1052540, (1052553, 1052552)) with { SourceAmount = 5 };
        Assert.AreEqual(
            "ARMOR PADDING\nSkill 1\n5 Rough Leather on Tanning Kit",
            RecipeBookService.FormatEntry(patch, "Armor Padding", Skill.Leatherworking, Name)
        );

        var tanning = Recipe(10012, (uint)Skill.Leatherworking, 1, 1052553, (1052552, 1052500)) with { TargetAmount = 3 };
        StringAssert.EndsWith(
            RecipeBookService.FormatEntry(tanning, "Rough Leather", Skill.Leatherworking, Name),
            "\nTanning Kit on 3 Tattered Beast Hide"
        );

        // a recipe from another skill names that skill
        var weaving = Recipe(10020, 26, 50, 1052553, (1052552, 1052500));
        StringAssert.StartsWith(
            RecipeBookService.FormatEntry(weaving, "X", Skill.Leatherworking, Name),
            "X\nWeaving 50\n"
        );
    }

    [TestMethod]
    public void FormatEntry_ExplainsRecipesWithNoResultItem()
    {
        var lining = new RecipeBookService.RecipeInfo(
            10011,
            (uint)Skill.Leatherworking,
            100,
            0,
            0,
            "You apply the Insulated Armor Lining to the armor.",
            new List<RecipeBookService.RecipeRow> { new(2037004, 35), new(2037004, 36) }
        );

        var entries = RecipeBookService.BuildEntries(
            new List<RecipeBookService.RecipeInfo> { lining },
            Skill.Leatherworking,
            new HashSet<uint>(),
            new HashSet<uint>(),
            Name
        );

        Assert.AreEqual(1, entries.Count);
        Assert.AreEqual(
            "FRIGID SHARD\nSkill 100\nFrigid Shard on Chainmail Basinet or Leather Bracers\nYou apply the Insulated Armor Lining to the armor.",
            entries[0]
        );
    }

    [TestMethod]
    public void BuildEntries_SortsEasiestFirstWithNoSkillCheckAtTheTop()
    {
        var recipes = new List<RecipeBookService.RecipeInfo>
        {
            Recipe(3, (uint)Skill.Cooking, 100, 1053942, (5795, 1053940)),
            Recipe(1, (uint)Skill.Cooking, 30, 1053942, (5795, 1053940)),
            Recipe(2, 0, 0, 1052553, (1052552, 1052500)),
        };

        var entries = RecipeBookService.BuildEntries(
            recipes,
            Skill.Cooking,
            new HashSet<uint> { 2 },
            new HashSet<uint>(),
            Name
        );

        Assert.AreEqual(3, entries.Count);
        StringAssert.Contains(entries[0], "No skill needed");
        StringAssert.Contains(entries[1], "Skill 30");
        StringAssert.Contains(entries[2], "Skill 100");
    }

    [TestMethod]
    public void FormatNameList_MergesSharedWords()
    {
        Assert.AreEqual("Crude Healing, Stamina or Mana Kit", RecipeBookService.FormatNameList(new uint[] { 628, 629, 630 }, Name));
        Assert.AreEqual("Coarse or Thick Fur", RecipeBookService.FormatNameList(new uint[] { 1052557, 1052559 }, Name));
        Assert.AreEqual(
            "Crude or Plain Kits (Healing, Stamina or Mana)",
            RecipeBookService.FormatNameList(new uint[] { 628, 629, 630, 631, 632, 633 }, Name)
        );
    }

    [TestMethod]
    public void SplitTier_ReadsTheQualityPrefix()
    {
        Assert.AreEqual((0, "Woven Bandage"), RecipeBookService.SplitTier("Woven Bandage"));
        Assert.AreEqual((1, "Woven Bandage"), RecipeBookService.SplitTier("Refined Woven Bandage"));
        Assert.AreEqual((2, "Woven Bandage"), RecipeBookService.SplitTier("Superior Woven Bandage"));
        Assert.AreEqual((3, "Woven Bandage"), RecipeBookService.SplitTier("Superb Woven Bandage"));
        Assert.AreEqual((4, "Woven Bandage"), RecipeBookService.SplitTier("Exquisite Woven Bandage"));
        Assert.AreEqual((5, "Woven Bandage"), RecipeBookService.SplitTier("Grand Woven Bandage"));
        Assert.AreEqual((6, "Woven Bandage"), RecipeBookService.SplitTier("Masterwork Woven Bandage"));
        Assert.AreEqual((0, "Superior"), RecipeBookService.SplitTier("Superior"));
    }

    [TestMethod]
    public void BuildEntries_GroupsTiersIntoOneEntry()
    {
        var weaving = (uint)Skill.Weaving;
        var recipes = new List<RecipeBookService.RecipeInfo>
        {
            Recipe(10023, weaving, 150, 1052564, (1052560, 1052565)) with { SourceAmount = 20 },
            Recipe(10020, weaving, 1, 1052561, (1052557, 1052565)) with { SourceAmount = 5 },
            Recipe(10021, weaving, 50, 1052562, (1052558, 1052565)) with { SourceAmount = 10 },
            Recipe(10022, weaving, 100, 1052563, (1052559, 1052565)) with { SourceAmount = 15 },
        };

        var entries = RecipeBookService.BuildEntries(recipes, Skill.Weaving, new HashSet<uint>(), new HashSet<uint>(), Name);

        Assert.AreEqual(1, entries.Count);
        Assert.AreEqual(
            "WOVEN BANDAGE\nFur on Furrier's Kit\n"
                + "Skill 1: Plain, 5 Coarse Fur\nSkill 50: Superior, 10 Fur\nSkill 100: Exquisite, 15 Thick Fur\nSkill 150: Masterwork, 20 Lustrous Fur",
            entries[0]
        );
    }

    [TestMethod]
    public void BuildEntries_BandagesOnKitsShareTheKitKinds()
    {
        RecipeBookService.RecipeInfo Bind(uint id, uint bandage, string bandageName, params uint[] kits)
        {
            return new RecipeBookService.RecipeInfo(
                id,
                0,
                0,
                0,
                0,
                $"You bind the {bandageName} into the kit, making it 10% more effective.",
                kits.Select(k => new RecipeBookService.RecipeRow(bandage, k)).ToList()
            );
        }

        var recipes = new List<RecipeBookService.RecipeInfo>
        {
            Bind(10024, 1052561, "Woven Bandage", 628, 629, 630),
            Bind(10025, 1052562, "Superior Woven Bandage", 631, 632, 633),
            Bind(10026, 1052562, "Superior Woven Bandage", 634, 635, 636),
        };

        var all = new HashSet<uint> { 10024, 10025, 10026 };
        var entries = RecipeBookService.BuildEntries(recipes, Skill.Weaving, all, new HashSet<uint>(), Name);

        Assert.AreEqual(1, entries.Count);
        Assert.AreEqual(
            "APPLYING WOVEN BANDAGE\nNo skill needed\nOn Healing, Stamina or Mana Kits:\n"
                + "Plain: Crude kits\nSuperior: Plain or Good kits\n"
                + "You bind the Woven Bandage into the kit, making it 10% more effective.",
            entries[0]
        );
    }

    [TestMethod]
    public void BuildEntries_NamesSalvageByMaterialAndWorkmanship()
    {
        var weaving = (uint)Skill.Weaving;
        var recipes = new List<RecipeBookService.RecipeInfo>
        {
            Recipe(10418, weaving, 1, 1052580, (1059040, 1052565), (1059042, 1052565), (1059080, 1052565)) with { SourceAmount = 5 },
            Recipe(10419, weaving, 50, 1052581, (1059043, 1052565), (1059044, 1052565), (1059083, 1052565)) with { SourceAmount = 10 },
        };

        var entries = RecipeBookService.BuildEntries(recipes, Skill.Weaving, new HashSet<uint>(), new HashSet<uint>(), Name, SalvageOf);

        Assert.AreEqual(1, entries.Count);
        Assert.AreEqual(
            "ARCANE WEAVE\nSalvage on Furrier's Kit\n(Linen or Wool)\nSkill 1: Plain, 5 of Wk 1-3\nSkill 50: Superior, 10 of Wk 4-5",
            entries[0]
        );

        // on its own, a salvage recipe still names the material
        Assert.AreEqual(
            "5 units of Linen or Wool salvage, Wk 1-3",
            RecipeBookService.DescribeItems(new uint[] { 1059040, 1059042, 1059080 }, 5, Name, SalvageOf)
        );
    }

    [TestMethod]
    public void BuildEntries_OneTierAloneStaysASingleEntry()
    {
        var recipes = new List<RecipeBookService.RecipeInfo>
        {
            Recipe(10021, (uint)Skill.Weaving, 50, 1052562, (1052558, 1052565)) with { SourceAmount = 10 },
        };

        var entries = RecipeBookService.BuildEntries(recipes, Skill.Weaving, new HashSet<uint>(), new HashSet<uint>(), Name);

        Assert.AreEqual("SUPERIOR WOVEN BANDAGE\nSkill 50\n10 Fur on Furrier's Kit", entries[0]);
    }

    [TestMethod]
    public void Paginate_KeepsEntriesWholeAndPagesWithinTheLimit()
    {
        var blocks = Enumerable.Range(0, 40).Select(i => $"Recipe {i:D2}\n" + new string('x', 60)).ToList();

        var pages = RecipeBookService.Paginate(blocks, 300);

        Assert.IsTrue(pages.Count > 1);
        Assert.IsTrue(pages.All(p => p.Length <= 300));

        // every entry is on exactly one page, in order, in one piece
        var joined = string.Join("\n\n", pages);
        Assert.AreEqual(string.Join("\n\n", blocks), joined);
        Assert.IsTrue(pages.All(p => p.StartsWith("Recipe ")));
    }

    [TestMethod]
    public void Paginate_SplitsABlockTooLongForOnePage()
    {
        var block = string.Join("\n", Enumerable.Range(0, 30).Select(i => $"line {i:D2} " + new string('y', 20)));

        var pages = RecipeBookService.Paginate(new List<string> { "intro", block, new string('z', 250) }, 100);

        Assert.IsTrue(pages.All(p => p.Length <= 100));
        Assert.IsTrue(pages.Any(p => p.Contains("line 29")));
        Assert.AreEqual(250, pages.Sum(p => p.Count(c => c == 'z')));
    }

    [TestMethod]
    public void BuildPageTexts_IntroThenRecipesThenTinkeringOnItsOwnPage()
    {
        var texts = RecipeBookService.BuildPageTexts(
            Skill.Cooking,
            new List<string> { "Pepper Steak - Skill 30\nPepper on Monster Steaks (Bundle)" },
            new List<string> { "Tinkering\n\nApply salvage." },
            hasStoredPages: false,
            maxChars: 1000
        );

        Assert.AreEqual(2, texts.Count);
        StringAssert.StartsWith(texts[0], "Cooking Recipes");
        StringAssert.Contains(texts[0], "Pepper Steak - Skill 30");
        StringAssert.StartsWith(texts[1], "Tinkering");

        // the Spellcrafter's Tome already has its own pages: no introduction, and no empty recipe page
        var tome = RecipeBookService.BuildPageTexts(
            Skill.Spellcrafting,
            new List<string>(),
            new List<string> { "Tinkering\n\nApply salvage." },
            hasStoredPages: true,
            maxChars: 1000
        );

        Assert.AreEqual(1, tome.Count);
        StringAssert.StartsWith(tome[0], "Tinkering");
    }

    [TestMethod]
    public void SkillNames_UseDaraletNames()
    {
        Assert.AreEqual("Weaving", RecipeBookService.GetSkillName(Skill.Weaving));
        Assert.AreEqual("Cooking", RecipeBookService.GetSkillName(Skill.Cooking));
    }

    [TestMethod]
    public void TinkeringGuide_ListsEachSkillsSalvage()
    {
        // five metals in each smithing book; Brass and Silver are in both
        var weaponsmithing = string.Join("\n", TinkeringGuide.GetBlocks(Skill.Weaponsmithing));
        StringAssert.Contains(weaponsmithing, "Iron\n+7.5% Damage, +2.5% Weapon Time.");
        StringAssert.Contains(weaponsmithing, "Brass\n+5% Damage, +2.5% Physical Defense.");
        Assert.IsFalse(weaponsmithing.Contains("Steel\n"));
        StringAssert.Contains(weaponsmithing, "imbues melee and thrown weapons");
        StringAssert.Contains(weaponsmithing, "Aquamarine: Cold Rending");
        Assert.IsFalse(weaponsmithing.Contains("Resource Penalty"));
        Assert.IsFalse(weaponsmithing.Contains("Armor Tempering"));
        Assert.IsFalse(weaponsmithing.Contains("Moonstone"));

        var armorsmithing = string.Join("\n", TinkeringGuide.GetBlocks(Skill.Armorsmithing));
        StringAssert.Contains(armorsmithing, "Steel\n+7.5% Armor and Ward, +0.5% stamina/mana cost penalty per slot.");
        StringAssert.Contains(armorsmithing, "Brass\n+5% Armor and Ward, +0.125% Physical Defense and Magic Defense per slot.");
        Assert.IsFalse(armorsmithing.Contains("Copper\n"));
        Assert.IsFalse(armorsmithing.Contains("Iron\n"));
        StringAssert.Contains(armorsmithing, "imbues heavy armor");
        StringAssert.Contains(armorsmithing, "Sunstone: Armor Tempering");
        Assert.IsFalse(armorsmithing.Contains("Weapon Time"));
        Assert.IsFalse(armorsmithing.Contains("Aquamarine"));

        var spellcrafting = string.Join("\n", TinkeringGuide.GetBlocks(Skill.Spellcrafting));
        StringAssert.Contains(spellcrafting, "Green Garnet\n");
        StringAssert.Contains(spellcrafting, "wands");

        // only the Jewelcrafting gems that do something are listed
        var jewelcrafting = string.Join("\n", TinkeringGuide.GetBlocks(Skill.Jewelcrafting));
        StringAssert.Contains(jewelcrafting, "Moonstone\n+2% Ward, +0.125% Mana Conversion.");
        StringAssert.Contains(jewelcrafting, "White Jade\n");
        StringAssert.Contains(jewelcrafting, "Carnelian\n+2% Ward, +0.125% Attack.");
        StringAssert.Contains(jewelcrafting, "Citrine\n");
        Assert.IsFalse(jewelcrafting.Contains("Agate"));
        Assert.IsFalse(jewelcrafting.Contains("Cold Rending"));
        Assert.IsFalse(jewelcrafting.Contains("Critical Strike"));
        StringAssert.Contains(jewelcrafting, "Black Opal: Resonance.");
        StringAssert.Contains(jewelcrafting, "Tourmaline: Deep Well.");

        // hides on light armor, fabrics on cloth armor; armor imbues only, no weapon-only gems
        var leatherworking = string.Join("\n", TinkeringGuide.GetBlocks(Skill.Leatherworking));
        StringAssert.Contains(leatherworking, "Gromnie Hide\n");
        StringAssert.Contains(leatherworking, "Mattekar Hide\n");
        StringAssert.Contains(leatherworking, "+0.25% Run per slot");
        StringAssert.Contains(leatherworking, "imbues light armor");
        StringAssert.Contains(leatherworking, "Sunstone: Armor Tempering");
        Assert.IsFalse(leatherworking.Contains("Wool"));
        Assert.IsFalse(leatherworking.Contains("Aquamarine"));

        var weaving = string.Join("\n", TinkeringGuide.GetBlocks(Skill.Weaving));
        StringAssert.Contains(weaving, "Wool\n");
        StringAssert.Contains(weaving, "imbues cloth armor");
        StringAssert.Contains(weaving, "Sunstone: Armor Tempering");
        Assert.IsFalse(weaving.Contains("Gromnie"));

        Assert.AreEqual(0, TinkeringGuide.GetBlocks(Skill.Cooking).Count);
        Assert.AreEqual(0, TinkeringGuide.GetBlocks(Skill.Alchemy).Count);
    }

    [TestMethod]
    public void TinkeringGuide_DescribesEverySalvageThatHasAnEffect()
    {
        // every material HandleTinkering does something with (all of TinkeringTarget except the inert jewel gems) has
        // a description in some book, so a new material can't be silently missing from the books
        var allText = string.Join(
            "\n",
            new[] { Skill.Weaponsmithing, Skill.Armorsmithing, Skill.Leatherworking, Skill.Woodworking, Skill.Spellcrafting, Skill.Jewelcrafting, Skill.Weaving, Skill.Gearcrafting }
                .SelectMany(TinkeringGuide.GetBlocks)
        );

        var inertJewels = new[]
        {
            MaterialType.Agate, MaterialType.Carnelian, MaterialType.LapisLazuli, MaterialType.RoseQuartz, MaterialType.Azurite, MaterialType.Citrine, MaterialType.GreenJade, MaterialType.Onyx,
            MaterialType.Peridot, MaterialType.RedJade, MaterialType.Serpentine, MaterialType.SmokeyQuartz,
            MaterialType.Turquoise, MaterialType.WhiteQuartz, MaterialType.YellowGarnet, MaterialType.YellowTopaz,
            MaterialType.Zircon,
        };

        foreach (var material in Salvage.TinkeringTarget.Keys.Where(k => k.HasValue).Select(k => k.Value))
        {
            if (inertJewels.Contains(material))
            {
                continue;
            }

            Assert.IsTrue(
                allText.Replace(" ", "").Contains(material.ToString(), System.StringComparison.OrdinalIgnoreCase),
                $"{material} has no tinkering description"
            );
        }
    }
}
