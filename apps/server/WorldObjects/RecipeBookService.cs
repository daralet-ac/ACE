using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ACE.Database;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity.PlayerUi;
using ACE.Server.Managers;

namespace ACE.Server.WorldObjects;

/// <summary>
/// Recipe Books: a Book weenie with PropertyInt.RecipeBookSkill set lists every recipe for that skill, generated from the
/// recipe and cook_book tables each time it's opened, so it's never out of date and nothing is stored on the item.
///
/// A recipe is listed when it uses the book's skill and involves a Daralet item (its source, target or result is a
/// custom WCID, 1,000,000 or above), which leaves out the retail recipes for items Daralet doesn't use.
/// PropertyString.RecipeBookIncludeRecipes adds recipes regardless (retail dyes, or recipes with no skill such as hide
/// processing) and RecipeBookExcludeRecipes removes them. After the recipes come the book's tinkering pages (see
/// TinkeringGuide).
///
/// A book's stored pages (the Spellcrafter's Tome keeps its discovered formulas there) are shown first and the
/// generated pages follow, so the Tome carries RecipeBookSkill too and gains the Spellcrafting tinkering pages.
/// Players can't add, edit or delete pages in a recipe book (see Player_Book).
/// </summary>
public static class RecipeBookService
{
    public const int DefaultCharsPerPage = 1000;

    /// <summary>
    /// Daralet's own weenies start here; anything below is retail.
    /// </summary>
    public const uint DaraletWcidStart = 1_000_000;

    /// <summary>
    /// A source or target list longer than this is shortened to "any of N items (e.g. A, B, C)".
    /// </summary>
    private const int MaxNamesListed = 3;

    /// <summary>
    /// Salvage materials listed by name before a list is shortened ("any of 41 kinds (e.g. Agate, Amber, Amethyst)").
    /// </summary>
    private const int MaxSalvageKindsListed = 8;

    private const int MaxEffectLength = 200;

    /// <summary>
    /// Jewel carving, whose difficulty is the gem's workmanship rather than the recipe's (RecipeManager.GetRecipeChance)
    /// </summary>
    private const uint JewelCarvingRecipe = 10000;

    private const string NoSkill = "No skill needed";

    /// <summary>
    /// Tier names, from a recipe result's name prefix (the craft grades, see CraftGrades).
    /// </summary>
    internal static readonly string[] TierNames = { "Plain", "Refined", "Superior", "Superb", "Exquisite", "Grand", "Masterwork" };

    private const string EntryGap = "\n\n";

    internal sealed record RecipeRow(uint SourceWcid, uint TargetWcid);

    /// <summary>
    /// A salvage stack's material ("Linen") and workmanship. Salvage stacks are all named "Salvage Wk1" and so on, so the
    /// books name them by these instead.
    /// </summary>
    internal sealed record SalvageInfo(string Material, int Workmanship);

    internal sealed record RecipeInfo(
        uint Id,
        uint Skill,
        uint Difficulty,
        uint SuccessWcid,
        uint SuccessAmount,
        string SuccessMessage,
        List<RecipeRow> Rows,
        uint SourceAmount = 1,
        uint TargetAmount = 1,
        bool ChanceVaries = false
    );

    /// <summary>
    /// One entry of a book: a recipe on its own, or the tiers of one item (Members, each with the tier its name says).
    /// The books' pages and the plugin's Recipes window (PlayerUiRecipeData) are both made from these.
    /// </summary>
    internal sealed record RecipeGroup(string Title, bool IsTiers, bool IsApply, uint RequiredSkill, uint Id, List<TierMember> Members);

    /// <summary>
    /// Formatted recipe entries per book setup (skill + include + exclude), built on first use. Cleared with the
    /// cookbook cache (/clearcache, content reimports).
    /// </summary>
    private static readonly Dictionary<string, List<string>> EntryCache = new();

    public static bool IsRecipeBook(WorldObject item)
    {
        return item?.GetProperty(PropertyInt.RecipeBookSkill) != null;
    }

    public static void ClearCache()
    {
        lock (EntryCache)
        {
            EntryCache.Clear();
        }

        PlayerUiRecipeData.ClearCache();
    }

    /// <summary>
    /// The pages to show for a book: its stored pages, followed by the generated recipe and tinkering pages when it's a
    /// recipe book.
    /// </summary>
    public static List<PropertiesBookPageData> GetPages(Book book, Player reader = null)
    {
        var pages = book.Biota.PropertiesBookPageData.Clone(book.BiotaDatabaseLock);

        var skillValue = book.GetProperty(PropertyInt.RecipeBookSkill);
        if (skillValue == null)
        {
            return pages;
        }

        var skill = (Skill)skillValue.Value;

        var maxChars = book.Biota.PropertiesBook?.MaxNumCharsPerPage ?? 0;
        if (maxChars <= 0)
        {
            maxChars = DefaultCharsPerPage;
        }

        var entries = GetRecipeEntries(
            skill,
            book.GetProperty(PropertyString.RecipeBookIncludeRecipes),
            book.GetProperty(PropertyString.RecipeBookExcludeRecipes)
        );

        var learned = reader == null ? new List<string>() : GetLearnedBlocks(reader, skill);

        var texts = BuildPageTexts(skill, entries, TinkeringGuide.GetBlocks(skill), pages.Count > 0, maxChars, learned);

        foreach (var text in texts)
        {
            pages.Add(
                new PropertiesBookPageData
                {
                    AuthorId = 0,
                    AuthorName = "",
                    AuthorAccount = "",
                    IgnoreAuthor = false,
                    PageText = text
                }
            );
        }

        return pages;
    }

    /// <summary>
    /// Lays out the generated part of a book: an introduction (unless the book already has stored pages), the recipes,
    /// then the tinkering pages starting on a page of their own.
    /// </summary>
    internal static List<string> BuildPageTexts(
        Skill skill,
        List<string> recipeEntries,
        List<string> tinkeringBlocks,
        bool hasStoredPages,
        int maxChars,
        List<string> learnedBlocks = null
    )
    {
        var recipeBlocks = new List<string>();

        if (!hasStoredPages)
        {
            recipeBlocks.Add(GetIntroduction(skill, recipeEntries.Count, tinkeringBlocks.Count > 0));
        }

        if (learnedBlocks != null)
        {
            recipeBlocks.AddRange(learnedBlocks);
        }

        recipeBlocks.AddRange(recipeEntries);

        var texts = Paginate(recipeBlocks, maxChars);
        texts.AddRange(Paginate(tinkeringBlocks, maxChars));

        return texts;
    }

    /// <summary>
    /// The reader's found recipes for this skill: one block each, with the quality and trait they learned
    /// </summary>
    internal static List<string> GetLearnedBlocks(Player reader, Skill skill)
    {
        var known = FoundRecipeRegistry.GetKnown(reader, skill);

        return FormatLearnedBlocks(known.Select(k => (k.Info.Name, k.Learned)).ToList());
    }

    internal static List<string> FormatLearnedBlocks(List<(string Name, LearnedRecipe Learned)> known)
    {
        var blocks = new List<string>();

        if (known.Count == 0)
        {
            return blocks;
        }

        var sb = new StringBuilder();
        sb.Append("Learned recipes\n");

        foreach (var (name, learned) in known)
        {
            sb.Append($"\n{name}: {FoundRecipe.Describe(learned)}");
        }

        blocks.Add(sb.ToString());

        return blocks;
    }

    private static string GetIntroduction(Skill skill, int recipeCount, bool hasTinkering)
    {
        var skillName = GetSkillName(skill);

        var sb = new StringBuilder();
        sb.Append($"{skillName} Recipes\n\n");

        if (recipeCount == 0)
        {
            sb.Append($"No {skillName} recipes are known yet.");
        }
        else
        {
            sb.Append("Easiest first. To make one, use the first item on the second.");
        }

        if (hasTinkering)
        {
            sb.Append("\n\nTinkering with salvage is at the back of this book.");
        }

        return sb.ToString();
    }

    public static string GetSkillName(Skill skill)
    {
        return skill.ToSentence();
    }

    private static List<string> GetRecipeEntries(Skill skill, string include, string exclude)
    {
        var key = $"{(int)skill}|{include}|{exclude}";

        lock (EntryCache)
        {
            if (EntryCache.TryGetValue(key, out var cached))
            {
                return cached;
            }
        }

        var includeIds = ParseRecipeIds(include);
        var excludeIds = ParseRecipeIds(exclude);

        var recipes = LoadRecipes(skill, includeIds);
        var entries = BuildEntries(recipes, skill, includeIds, excludeIds, GetWeenieName, GetSalvageInfo);

        lock (EntryCache)
        {
            EntryCache[key] = entries;
        }

        return entries;
    }

    /// <summary>
    /// Every recipe that uses this skill, and the ones a book includes regardless, from the recipe and cook_book tables.
    /// </summary>
    internal static List<RecipeInfo> LoadRecipes(Skill skill, HashSet<uint> includeIds)
    {
        var rows = DatabaseManager.World.GetCookbooksForRecipeBook((uint)skill, includeIds.ToList());

        return rows.Where(r => r.Recipe != null)
            .GroupBy(r => r.RecipeId)
            .Select(g =>
            {
                var recipe = g.First().Recipe;
                return new RecipeInfo(
                    recipe.Id,
                    recipe.Skill,
                    recipe.Difficulty,
                    recipe.SuccessWCID,
                    recipe.SuccessAmount,
                    recipe.SuccessMessage,
                    g.Select(r => new RecipeRow(r.SourceWCID, r.TargetWCID)).ToList(),
                    recipe.SuccessDestroySourceChance > 0 ? recipe.SuccessDestroySourceAmount : 1,
                    recipe.SuccessDestroyTargetChance > 0 ? recipe.SuccessDestroyTargetAmount : 1,
                    // tinkering, and jewel carving (RecipeManager.GetRecipeChance), go by the item's workmanship too
                    recipe.IsTinkering() || recipe.Id == JewelCarvingRecipe
                );
            })
            .ToList();
    }

    internal static string GetWeenieName(uint wcid)
    {
        var weenie = DatabaseManager.World.GetCachedWeenie(wcid);

        return weenie?.GetName() ?? $"Unknown Item ({wcid})";
    }

    internal static SalvageInfo GetSalvageInfo(uint wcid)
    {
        var weenie = DatabaseManager.World.GetCachedWeenie(wcid);
        if (weenie == null)
        {
            return null;
        }

        var material = weenie.GetProperty(PropertyInt.MaterialType);
        var workmanship = weenie.GetProperty(PropertyInt.ItemWorkmanship);
        var name = weenie.GetName();

        if (material is null or 0 || workmanship is null || name == null || !name.StartsWith("Salvage", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return new SalvageInfo(RecipeManager.GetMaterialName((MaterialType)material.Value), workmanship.Value);
    }

    /// <summary>
    /// Picks the book's recipes and formats them, easiest first. Recipes that make the plain, Superior, Exquisite and
    /// Masterwork versions of one item (or use them, like bandages on kits) share one entry with a line per tier.
    /// </summary>
    internal static List<string> BuildEntries(
        List<RecipeInfo> recipes,
        Skill skill,
        HashSet<uint> includeIds,
        HashSet<uint> excludeIds,
        Func<uint, string> getName,
        Func<uint, SalvageInfo> getSalvage = null
    )
    {
        getSalvage ??= _ => null;

        return GroupRecipes(recipes, skill, includeIds, excludeIds, getName)
            .Select(g =>
                g.IsTiers
                    ? FormatTierGroup(g.Members, g.Title, g.IsApply, skill, getName, getSalvage)
                    : FormatEntry(g.Members[0].Recipe, g.Title, skill, getName, getSalvage)
            )
            .ToList();
    }

    /// <summary>
    /// The book's recipes as entries, easiest first: the tiers of one item together, the rest on their own.
    /// </summary>
    internal static List<RecipeGroup> GroupRecipes(
        List<RecipeInfo> recipes,
        Skill skill,
        HashSet<uint> includeIds,
        HashSet<uint> excludeIds,
        Func<uint, string> getName
    )
    {
        var listed = recipes.Where(r => IsListed(r, skill, includeIds, excludeIds)).ToList();

        var groups = new List<RecipeGroup>();
        var grouped = new HashSet<RecipeInfo>();

        var tierGroups = listed
            .Select(r => (Recipe: r, TierName: GetTierName(r, getName)))
            .Where(x => x.TierName != null)
            .Select(x =>
            {
                var (tier, baseName) = SplitTier(x.TierName);
                return (x.Recipe, x.TierName, Tier: tier, BaseName: baseName);
            })
            .GroupBy(x => (Base: x.BaseName.ToLowerInvariant(), x.Recipe.Skill, IsApply: x.Recipe.SuccessWcid == 0))
            .Where(g => g.Select(x => x.Tier).Distinct().Count() > 1);

        foreach (var group in tierGroups)
        {
            var members = group.Select(x => new TierMember(x.Recipe, x.Tier, x.TierName)).ToList();

            foreach (var member in members)
            {
                grouped.Add(member.Recipe);
            }

            groups.Add(
                new RecipeGroup(
                    group.First().BaseName,
                    true,
                    group.Key.IsApply,
                    members.Min(m => GetRequiredSkill(m.Recipe)),
                    members.Min(m => m.Recipe.Id),
                    members
                )
            );
        }

        foreach (var recipe in listed.Where(r => !grouped.Contains(r)))
        {
            groups.Add(
                new RecipeGroup(
                    GetTitle(recipe, getName),
                    false,
                    recipe.SuccessWcid == 0,
                    GetRequiredSkill(recipe),
                    recipe.Id,
                    [new TierMember(recipe, 0, null)]
                )
            );
        }

        return groups
            .OrderBy(g => g.RequiredSkill)
            .ThenBy(g => g.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(g => g.Id)
            .ToList();
    }

    internal static bool IsListed(RecipeInfo recipe, Skill skill, HashSet<uint> includeIds, HashSet<uint> excludeIds)
    {
        if (recipe.Rows.Count == 0 || excludeIds.Contains(recipe.Id))
        {
            return false;
        }

        if (includeIds.Contains(recipe.Id))
        {
            return true;
        }

        return recipe.Skill == (uint)skill && IsDaraletRecipe(recipe);
    }

    internal static bool IsDaraletRecipe(RecipeInfo recipe)
    {
        return recipe.SuccessWcid >= DaraletWcidStart
            || recipe.Rows.Any(r => r.SourceWcid >= DaraletWcidStart || r.TargetWcid >= DaraletWcidStart);
    }

    /// <summary>
    /// The skill a recipe checks, or 0 when there's no skill check.
    /// </summary>
    internal static uint GetRequiredSkill(RecipeInfo recipe)
    {
        return recipe.Skill > 0 && recipe.Difficulty > 0 ? recipe.Difficulty : 0;
    }

    /// <summary>
    /// "Skill 50" for the book's own skill, "Weaving 50" for another skill, or null when there's no skill check.
    /// </summary>
    internal static string GetSkillLabel(RecipeInfo recipe, Skill bookSkill)
    {
        if (GetRequiredSkill(recipe) == 0)
        {
            return null;
        }

        return recipe.Skill == (uint)bookSkill
            ? $"Skill {recipe.Difficulty}"
            : $"{GetSkillName((Skill)recipe.Skill)} {recipe.Difficulty}";
    }

    private static string GetTitle(RecipeInfo recipe, Func<uint, string> getName)
    {
        if (recipe.SuccessWcid != 0)
        {
            var name = getName(recipe.SuccessWcid);
            return recipe.SuccessAmount > 1 ? $"{name} x{recipe.SuccessAmount}" : name;
        }

        return FormatNameList(recipe.Rows.Select(r => r.SourceWcid), getName);
    }

    /// <summary>
    /// The name a recipe's tier is read from: what it makes, or for a recipe with no result (a bandage bound into a
    /// kit), the one item it's used with.
    /// </summary>
    private static string GetTierName(RecipeInfo recipe, Func<uint, string> getName)
    {
        if (recipe.SuccessWcid != 0)
        {
            return getName(recipe.SuccessWcid);
        }

        var names = recipe.Rows.Select(r => getName(r.SourceWcid)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        return names.Count == 1 ? names[0] : null;
    }

    /// <summary>
    /// "Woven Bandage" is tier 0, "Refined Woven Bandage" tier 1 of "Woven Bandage", "Superior …" 2, up to "Masterwork …" 6.
    /// </summary>
    internal static (int Tier, string BaseName) SplitTier(string name)
    {
        for (var tier = 0; tier < TierNames.Length; tier++)
        {
            var prefix = TierNames[tier] + " ";

            if (tier != 0 && name.Length > prefix.Length && name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return (tier, name[prefix.Length..]);
            }
        }

        return (0, name);
    }

    internal static string FormatEntry(
        RecipeInfo recipe,
        string title,
        Skill bookSkill,
        Func<uint, string> getName,
        Func<uint, SalvageInfo> getSalvage = null
    )
    {
        getSalvage ??= _ => null;

        var sb = new StringBuilder();

        sb.Append(title.ToUpperInvariant());
        sb.Append('\n');
        sb.Append(GetSkillLabel(recipe, bookSkill) ?? NoSkill);

        var sources = DescribeItems(recipe.Rows.Select(r => r.SourceWcid), recipe.SourceAmount, getName, getSalvage);
        var targets = DescribeItems(recipe.Rows.Select(r => r.TargetWcid), recipe.TargetAmount, getName, getSalvage);

        sb.Append($"\n{sources} on {targets}");

        var effect = GetEffect(recipe, null, null);
        if (effect != null)
        {
            sb.Append($"\n{effect}");
        }

        return sb.ToString();
    }

    internal sealed record TierMember(RecipeInfo Recipe, int Tier, string TierName);

    private static string FormatTierGroup(
        List<TierMember> members,
        string baseName,
        bool isApply,
        Skill bookSkill,
        Func<uint, string> getName,
        Func<uint, SalvageInfo> getSalvage
    )
    {
        var sb = new StringBuilder();

        sb.Append(isApply ? $"APPLYING {baseName.ToUpperInvariant()}" : baseName.ToUpperInvariant());

        // the skill goes on its own line when every tier needs the same, otherwise at the start of each tier's line
        var labels = members.Select(m => GetSkillLabel(m.Recipe, bookSkill)).Distinct().ToList();
        var sharedLabel = labels.Count == 1;

        if (sharedLabel)
        {
            sb.Append('\n');
            sb.Append(labels[0] ?? NoSkill);
        }

        var lines = members
            .GroupBy(m => (m.Tier, Label: GetSkillLabel(m.Recipe, bookSkill)))
            .OrderBy(g => g.Key.Tier)
            .ThenBy(g => g.Min(m => GetRequiredSkill(m.Recipe)))
            .Select(g => (g.Key.Tier, g.Key.Label, Recipes: g.Select(m => m.Recipe).ToList()))
            .ToList();

        string Prefix(int tier, string label)
        {
            return sharedLabel ? $"{TierNames[tier]}: " : $"{label ?? NoSkill}: {TierNames[tier]}, ";
        }

        if (isApply)
        {
            AppendApplyLines(sb, lines, Prefix, getName, getSalvage);
        }
        else
        {
            AppendCraftLines(sb, members, lines, Prefix, getName, getSalvage);
        }

        var effects = members
            .Select(m => GetEffect(m.Recipe, m.TierName, baseName))
            .Where(e => e != null)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var effect in effects)
        {
            sb.Append($"\n{effect}");
        }

        return sb.ToString();
    }

    /// <summary>
    /// A tier group that makes things: the tool and the material once ("Fur on Furrier's Kit"), then each tier's amount.
    /// </summary>
    private static void AppendCraftLines(
        StringBuilder sb,
        List<TierMember> members,
        List<(int Tier, string Label, List<RecipeInfo> Recipes)> lines,
        Func<int, string, string> prefix,
        Func<uint, string> getName,
        Func<uint, SalvageInfo> getSalvage
    )
    {
        static string SetKey(IEnumerable<uint> wcids)
        {
            return string.Join(",", wcids.Distinct().OrderBy(w => w));
        }

        var sameTarget = members.Select(m => SetKey(m.Recipe.Rows.Select(r => r.TargetWcid))).Distinct().Count() == 1;
        var sameSource = members.Select(m => SetKey(m.Recipe.Rows.Select(r => r.SourceWcid))).Distinct().Count() == 1;

        if (!sameTarget && !sameSource)
        {
            foreach (var line in lines)
            {
                var recipe = line.Recipes[0];
                var sources = DescribeItems(line.Recipes.SelectMany(r => r.Rows.Select(x => x.SourceWcid)), recipe.SourceAmount, getName, getSalvage);
                var targets = DescribeItems(line.Recipes.SelectMany(r => r.Rows.Select(x => x.TargetWcid)), recipe.TargetAmount, getName, getSalvage);

                sb.Append($"\n{prefix(line.Tier, line.Label)}{sources} on {targets}{GetMakes(recipe)}");
            }

            return;
        }

        // the tool is the side every tier shares; the material is the side that changes
        var toolIsTarget = sameTarget;

        IEnumerable<uint> Tools(RecipeInfo r)
        {
            return toolIsTarget ? r.Rows.Select(x => x.TargetWcid) : r.Rows.Select(x => x.SourceWcid);
        }

        IEnumerable<uint> Materials(RecipeInfo r)
        {
            return toolIsTarget ? r.Rows.Select(x => x.SourceWcid) : r.Rows.Select(x => x.TargetWcid);
        }

        var tool = FormatNameList(Tools(members[0].Recipe), getName);

        var allMaterials = members.SelectMany(m => Materials(m.Recipe)).Distinct().ToList();
        var salvage = allMaterials.Select(getSalvage).ToList();
        var isSalvage = salvage.All(s => s != null);

        var materialWord = isSalvage
            ? "Salvage"
            : GetCommonLastWord(allMaterials.Select(getName).ToList()) ?? "Materials";

        sb.Append(toolIsTarget ? $"\n{materialWord} on {tool}" : $"\n{tool} on {materialWord}");

        if (isSalvage)
        {
            var kinds = salvage.Select(s => s.Material).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            sb.Append($"\n({FormatList(kinds, MaxSalvageKindsListed, "kinds")})");
        }

        foreach (var line in lines)
        {
            var recipe = line.Recipes[0];
            var amount = toolIsTarget ? recipe.SourceAmount : recipe.TargetAmount;
            var wcids = line.Recipes.SelectMany(Materials).ToList();

            var text = isSalvage
                ? (amount > 1 ? $"{amount} of " : "") + FormatWorkmanship(wcids.Select(getSalvage))
                : FormatAmount(amount, FormatNameList(wcids, getName));

            sb.Append($"\n{prefix(line.Tier, line.Label)}{text}{GetMakes(recipe)}");
        }
    }

    /// <summary>
    /// A tier group that's used on something, like bandages on kits: what each tier goes on, with the kinds of target
    /// pulled out when every tier takes the same ones ("On Healing, Stamina or Mana Kits:", then "Poor: Crude kits").
    /// </summary>
    private static void AppendApplyLines(
        StringBuilder sb,
        List<(int Tier, string Label, List<RecipeInfo> Recipes)> lines,
        Func<int, string, string> prefix,
        Func<uint, string> getName,
        Func<uint, SalvageInfo> getSalvage
    )
    {
        var lineTargets = lines
            .Select(l => l.Recipes.SelectMany(r => r.Rows.Select(x => getName(x.TargetWcid))).Distinct(StringComparer.OrdinalIgnoreCase).ToList())
            .ToList();

        var allTargets = lineTargets.SelectMany(t => t).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        static List<string> FirstWords(List<string> names)
        {
            return names.Select(n => n.Split(' ')[0]).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        // every tier takes every kind (each line is its firsts times all the middles)
        if (
            TryFactorNames(allTargets, out _, out var middles, out var last)
            && middles.All(m => m.Length > 0)
            && lineTargets.All(t => t.Count == FirstWords(t).Count * middles.Count)
        )
        {
            sb.Append($"\nOn {JoinOr(middles)} {Plural(last)}:");

            for (var i = 0; i < lines.Count; i++)
            {
                var firsts = FirstWords(lineTargets[i]);
                sb.Append($"\n{prefix(lines[i].Tier, lines[i].Label)}{JoinOr(firsts)} {Plural(last).ToLowerInvariant()}");
            }

            return;
        }

        foreach (var line in lines)
        {
            var recipe = line.Recipes[0];
            var targets = DescribeItems(line.Recipes.SelectMany(r => r.Rows.Select(x => x.TargetWcid)), recipe.TargetAmount, getName, getSalvage);
            sb.Append($"\n{prefix(line.Tier, line.Label)}{targets}");
        }
    }

    /// <summary>
    /// The recipe's message, for recipes with no result item (it explains what the recipe does). In a tier group the
    /// tier's item name is replaced by the plain name, so the tiers can share one line.
    /// </summary>
    internal static string GetEffect(RecipeInfo recipe, string tierName, string baseName)
    {
        // some messages are just "." placeholders
        if (recipe.SuccessWcid != 0 || recipe.SuccessMessage == null || !recipe.SuccessMessage.Any(char.IsLetter))
        {
            return null;
        }

        var effect = recipe.SuccessMessage.Trim();

        if (tierName != null && baseName != null)
        {
            effect = effect.Replace(tierName, baseName, StringComparison.OrdinalIgnoreCase);
        }

        if (effect.Length > MaxEffectLength)
        {
            effect = effect[..(MaxEffectLength - 3)].TrimEnd() + "...";
        }

        return effect;
    }

    private static string GetMakes(RecipeInfo recipe)
    {
        return recipe.SuccessWcid != 0 && recipe.SuccessAmount > 1 ? $", makes {recipe.SuccessAmount}" : "";
    }

    private static string FormatAmount(uint amount, string names)
    {
        return amount > 1 ? $"{amount} {names}" : names;
    }

    /// <summary>
    /// Names a set of items, with salvage named by its material and workmanship ("Linen or Wool salvage, Wk 1-3")
    /// instead of the stack's own name, and an amount in front when the recipe uses several.
    /// </summary>
    internal static string DescribeItems(
        IEnumerable<uint> wcids,
        uint amount,
        Func<uint, string> getName,
        Func<uint, SalvageInfo> getSalvage
    )
    {
        var distinct = wcids.Distinct().ToList();
        var salvage = distinct.Select(w => (Wcid: w, Info: getSalvage(w))).ToList();

        var parts = new List<string>();

        var others = salvage.Where(s => s.Info == null).Select(s => s.Wcid).ToList();
        if (others.Count > 0)
        {
            parts.Add(FormatAmount(amount, FormatNameList(others, getName)));
        }

        var salvageInfo = salvage.Where(s => s.Info != null).Select(s => s.Info).ToList();
        if (salvageInfo.Count > 0)
        {
            var kinds = salvageInfo.Select(s => s.Material).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var text = $"{FormatList(kinds, MaxSalvageKindsListed, "kinds")} salvage, {FormatWorkmanship(salvageInfo)}";

            parts.Add(amount > 1 ? $"{amount} units of {text}" : text);
        }

        return string.Join(" or ", parts);
    }

    /// <summary>
    /// "Wk 4" or "Wk 1-3".
    /// </summary>
    private static string FormatWorkmanship(IEnumerable<SalvageInfo> salvage)
    {
        var levels = salvage.Where(s => s != null).Select(s => s.Workmanship).ToList();

        if (levels.Count == 0)
        {
            return "";
        }

        var min = levels.Min();
        var max = levels.Max();

        return min == max ? $"Wk {min}" : $"Wk {min}-{max}";
    }

    /// <summary>
    /// The last word every name shares ("Fur" for Coarse Fur, Fur and Thick Fur), or null.
    /// </summary>
    private static string GetCommonLastWord(List<string> names)
    {
        if (names.Count == 0)
        {
            return null;
        }

        var last = names[0].Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();

        if (last == null)
        {
            return null;
        }

        return names.All(n => n.Split(' ', StringSplitOptions.RemoveEmptyEntries).LastOrDefault()?.Equals(last, StringComparison.OrdinalIgnoreCase) == true)
            ? last
            : null;
    }

    /// <summary>
    /// Splits names like "Crude Healing Kit, Crude Mana Kit, Plain Healing Kit, Plain Mana Kit" into firsts (Crude,
    /// Plain), middles (Healing, Mana) and the shared last word (Kit), when the names are exactly every first with every
    /// middle. A middle is empty for two-word names ("Leather Bracers", "Scalemail Bracers").
    /// </summary>
    internal static bool TryFactorNames(IReadOnlyList<string> names, out List<string> firsts, out List<string> middles, out string last)
    {
        firsts = null;
        middles = null;
        last = null;

        var distinct = names.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (distinct.Count < 2)
        {
            return false;
        }

        var parts = distinct.Select(n => n.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToList();
        if (parts.Any(p => p.Length < 2))
        {
            return false;
        }

        var lastWord = parts[0][^1];
        if (parts.Any(p => !p[^1].Equals(lastWord, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        var firstWords = parts.Select(p => p[0]).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var middleWords = parts.Select(p => string.Join(" ", p[1..^1])).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        if (firstWords.Count * middleWords.Count != distinct.Count)
        {
            return false;
        }

        var set = distinct.ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var first in firstWords)
        {
            foreach (var middle in middleWords)
            {
                var name = middle.Length == 0 ? $"{first} {lastWord}" : $"{first} {middle} {lastWord}";
                if (!set.Contains(name))
                {
                    return false;
                }
            }
        }

        firsts = firstWords;
        middles = middleWords;
        last = lastWord;
        return true;
    }

    private static string Plural(string word)
    {
        return word.EndsWith("s", StringComparison.OrdinalIgnoreCase) ? word : word + "s";
    }

    /// <summary>
    /// "A", "A or B", "A, B or C".
    /// </summary>
    private static string JoinOr(IReadOnlyList<string> names)
    {
        if (names.Count == 0)
        {
            return "";
        }

        if (names.Count == 1)
        {
            return names[0];
        }

        return string.Join(", ", names.Take(names.Count - 1)) + " or " + names[^1];
    }

    /// <summary>
    /// JoinOr, or "any of 12 {noun} (e.g. A, B, C)" past maxListed.
    /// </summary>
    private static string FormatList(List<string> names, int maxListed, string noun)
    {
        if (names.Count > maxListed)
        {
            return $"any of {names.Count} {noun} (e.g. {string.Join(", ", names.Take(MaxNamesListed))})";
        }

        return JoinOr(names);
    }

    /// <summary>
    /// "A", "A or B", "A, B or C", or "any of 12 items (e.g. A, B, C)", with duplicate names (items that share a name)
    /// listed once. Names that share their words are merged: "Crude Healing, Stamina or Mana Kit", "Rough or Cured
    /// Leather".
    /// </summary>
    internal static string FormatNameList(IEnumerable<uint> wcids, Func<uint, string> getName)
    {
        var names = wcids.Distinct().Select(getName).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        if (names.Count == 0)
        {
            return "";
        }

        if (names.Count == 1)
        {
            return names[0];
        }

        if (
            TryFactorNames(names, out var firsts, out var middles, out var last)
            && firsts.Count <= MaxNamesListed
            && middles.Count <= MaxNamesListed
        )
        {
            if (middles.Count == 1)
            {
                var middle = middles[0].Length > 0 ? $" {middles[0]}" : "";
                return $"{JoinOr(firsts)}{middle} {last}";
            }

            if (firsts.Count == 1)
            {
                return $"{firsts[0]} {JoinOr(middles)} {last}";
            }

            return $"{JoinOr(firsts)} {Plural(last)} ({JoinOr(middles)})";
        }

        return FormatList(names, MaxNamesListed, "items");
    }

    /// <summary>
    /// Parses "1654-1659, 10012" into a set of recipe IDs. Anything that isn't a number or a range is ignored.
    /// </summary>
    internal static HashSet<uint> ParseRecipeIds(string text)
    {
        var result = new HashSet<uint>();

        if (string.IsNullOrWhiteSpace(text))
        {
            return result;
        }

        foreach (var part in text.Split(new[] { ',', ';', ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var range = part.Split('-');

            if (range.Length == 1 && uint.TryParse(range[0], out var id))
            {
                result.Add(id);
            }
            else if (
                range.Length == 2
                && uint.TryParse(range[0], out var first)
                && uint.TryParse(range[1], out var last)
                && first <= last
                && last - first < 100_000
            )
            {
                for (var i = first; i <= last; i++)
                {
                    result.Add(i);
                }
            }
        }

        return result;
    }

    /// <summary>
    /// Packs blocks onto pages of at most maxChars, a blank line apart, never splitting a block across pages unless it
    /// can't fit on a page by itself (then it splits by line, and a line that's too long by characters).
    /// </summary>
    internal static List<string> Paginate(List<string> blocks, int maxChars)
    {
        var pages = new List<string>();
        var current = new StringBuilder();

        void Flush()
        {
            if (current.Length > 0)
            {
                pages.Add(current.ToString());
                current.Clear();
            }
        }

        void Add(string piece, string separator)
        {
            if (current.Length > 0 && current.Length + separator.Length + piece.Length > maxChars)
            {
                Flush();
            }

            if (current.Length > 0)
            {
                current.Append(separator);
            }

            current.Append(piece);
        }

        foreach (var block in blocks)
        {
            if (block.Length <= maxChars)
            {
                Add(block, EntryGap);
                continue;
            }

            var separator = EntryGap;

            foreach (var line in block.Split('\n'))
            {
                for (var start = 0; start < line.Length || start == 0; start += maxChars)
                {
                    var length = Math.Min(maxChars, line.Length - start);
                    Add(line.Substring(start, length), separator);
                    separator = "\n";

                    if (line.Length == 0)
                    {
                        break;
                    }
                }
            }
        }

        Flush();

        return pages;
    }
}
