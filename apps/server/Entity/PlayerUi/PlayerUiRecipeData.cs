using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ACE.Database;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Commands.Handlers;
using ACE.Server.Entity.Actions;
using ACE.Server.Managers;
using ACE.Server.WorldObjects;

namespace ACE.Server.Entity.PlayerUi;

/// <summary>
/// The trade recipes, for the plugin's Recipes window: what the Recipe Books list (RecipeBookService) as data rather than
/// pages, which found recipes teach each one (FoundRecipeRegistry), and what the player has learned.
/// </summary>
public static class PlayerUiRecipeData
{
    /// <summary>The trade skills, in the order the window lists them.</summary>
    internal static readonly Skill[] TradeSkills =
    [
        Skill.Alchemy,
        Skill.Armorsmithing,
        Skill.Cooking,
        Skill.Gearcrafting,
        Skill.Jewelcrafting,
        Skill.Leatherworking,
        Skill.Spellcrafting,
        Skill.Weaponsmithing,
        Skill.Weaving,
        Skill.Woodworking,
    ];

    /// <summary>
    /// An item standing for more than this many weenies (any salvage of a kind of armor) is sent without their WCIDs.
    /// </summary>
    internal const int MaxWcids = 30;

    /// <summary>An item's icon and the layers under and over it.</summary>
    internal sealed record ItemIcon(uint Icon, uint Underlay, uint Overlay);

    /// <summary>
    /// Every book asked for since the recipes last changed, each built once, off the world thread.
    /// </summary>
    private static readonly ConcurrentDictionary<Skill, Task<PlayerUiRecipeBook>> Books = new();

    /// <summary>Starts at the time, so a restarted server's isn't one a plugin has seen.</summary>
    private static long version = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    /// <summary>The recipes or found recipes changed (/clearcache, a content import): the books are built afresh.</summary>
    public static void ClearCache()
    {
        Interlocked.Increment(ref version);
        Books.Clear();
    }

    public static PlayerUiRecipes GetRecipes(Player player)
    {
        var skills = TradeSkills
            .Select(skill =>
            {
                var creatureSkill = player.GetCreatureSkill(skill, false);
                var training = creatureSkill?.AdvancementClass ?? SkillAdvancementClass.Untrained;

                return new PlayerUiRecipeSkill(
                    (int)skill,
                    RecipeBookService.GetSkillName(skill),
                    // what RecipeManager.GetRecipeChance checks
                    (int)(creatureSkill?.Current ?? 0) + player.LumAugSkilledCraft,
                    (training < SkillAdvancementClass.Trained ? SkillAdvancementClass.Untrained : training).ToString()
                );
            })
            .ToList();

        var learned = FoundRecipeRegistry
            .Items.Select(info => (info.Wcid, Learned: FoundRecipeRegistry.GetLearned(player, info.Wcid)))
            .Where(x => x.Learned != null)
            .OrderBy(x => x.Wcid)
            .Select(x => new PlayerUiLearnedRecipe(x.Wcid, x.Learned.Value.Bountiful, x.Learned.Value.Thrifty, x.Learned.Value.Deft))
            .ToList();

        return new PlayerUiRecipes(Interlocked.Read(ref version), skills, learned);
    }

    /// <summary>
    /// Answers @playerui recipebook: at once when the book's been built, else once it has been, on the world thread.
    /// </summary>
    public static void RequestBook(Player player, string word)
    {
        if (!int.TryParse(word, out var id) || !TradeSkills.Contains((Skill)id))
        {
            Send(player, NoBook(id, "That isn't a trade skill."));
            return;
        }

        var skill = (Skill)id;
        var book = Books.GetOrAdd(skill, s => Task.Run(() => Build(s)));

        if (book.IsCompletedSuccessfully)
        {
            Send(player, book.Result);
            return;
        }

        book.ContinueWith(done =>
        {
            if (!done.IsCompletedSuccessfully)
            {
                Serilog.Log.Error(done.Exception, "[PLAYERUI] Building the {Skill} recipe book failed", skill);
                // tried again the next time it's asked for
                Books.TryRemove(new KeyValuePair<Skill, Task<PlayerUiRecipeBook>>(skill, done));
            }

            WorldManager.EnqueueAction(new ActionEventDelegate(() =>
            {
                if (PlayerManager.GetOnlinePlayer(player.Guid.Full) == player)
                {
                    Send(player, done.IsCompletedSuccessfully ? done.Result : NoBook(id, "The server couldn't read these recipes."));
                }
            }));
        });
    }

    private static void Send(Player player, PlayerUiRecipeBook book)
    {
        // Woodworking's is 70 KB of JSON, every arrow with every head: packed, or it'd be hundreds of chat lines
        foreach (var message in PlayerUiProtocol.BuildPackedMessages("recipebook", book))
        {
            CommandHandlerHelper.WriteOutputInfo(player.Session, message, ChatMessageType.Broadcast);
        }
    }

    private static PlayerUiRecipeBook NoBook(int skill, string problem)
    {
        return new PlayerUiRecipeBook(Interlocked.Read(ref version), skill, problem, [], [], [], []);
    }

    private static PlayerUiRecipeBook Build(Skill skill)
    {
        // read first: recipes changed while it's being built count as newer than it
        var builtFor = Interlocked.Read(ref version);

        // the book's own weenie says which recipes it adds and leaves out
        var bookWcid = DatabaseManager
            .World.GetWeenieClassIdsByInt(PropertyInt.RecipeBookSkill)
            .Where(b => b.Value == (int)skill)
            .Select(b => b.ClassId)
            .Order()
            .FirstOrDefault();
        var book = bookWcid != 0 ? DatabaseManager.World.GetCachedWeenie(bookWcid) : null;

        var includeIds = RecipeBookService.ParseRecipeIds(book?.GetProperty(PropertyString.RecipeBookIncludeRecipes));
        var excludeIds = RecipeBookService.ParseRecipeIds(book?.GetProperty(PropertyString.RecipeBookExcludeRecipes));

        return Build(
            builtFor,
            skill,
            RecipeBookService.LoadRecipes(skill, includeIds),
            includeIds,
            excludeIds,
            FoundRecipeRegistry.Items,
            RecipeBookService.GetWeenieName,
            RecipeBookService.GetSalvageInfo,
            GetIcon
        );
    }

    /// <summary>The book as data, from its recipes and the found recipes, with nothing read from the database.</summary>
    internal static PlayerUiRecipeBook Build(
        long builtFor,
        Skill skill,
        List<RecipeBookService.RecipeInfo> recipes,
        HashSet<uint> includeIds,
        HashSet<uint> excludeIds,
        IReadOnlyCollection<FoundRecipeInfo> foundRecipes,
        Func<uint, string> getName,
        Func<uint, RecipeBookService.SalvageInfo> getSalvage,
        Func<uint, ItemIcon> getIcon
    )
    {
        var items = new List<PlayerUiRecipeItem>();
        var places = new Dictionary<string, int>();

        int Item(IEnumerable<uint> wcids)
        {
            var set = wcids.Distinct().Order().ToList();
            var key = string.Join(",", set);

            if (!places.TryGetValue(key, out var place))
            {
                var icon = getIcon(set[0]);
                place = places[key] = items.Count;
                items.Add(
                    new PlayerUiRecipeItem(
                        RecipeBookService.DescribeItems(set, 1, getName, getSalvage),
                        icon.Icon,
                        icon.Underlay != 0 ? icon.Underlay : null,
                        icon.Overlay != 0 ? icon.Overlay : null,
                        set.Count <= MaxWcids ? set : null
                    )
                );
            }

            return place;
        }

        var teachers = foundRecipes
            .SelectMany(f => f.RecipeIds.Select(id => (Id: id, f.Wcid)))
            .ToLookup(x => x.Id, x => x.Wcid);

        List<uint> Teachers(uint recipeId) => teachers[recipeId].Order().ToList();

        var entries = new List<PlayerUiRecipe>();

        foreach (var group in RecipeBookService.GroupRecipes(recipes, skill, includeIds, excludeIds, getName))
        {
            // recipes for the same tier at the same difficulty are one step, as they're one line in the book
            var steps = group
                .Members.GroupBy(m =>
                    (
                        m.Tier,
                        m.Recipe.Skill,
                        m.Recipe.Difficulty,
                        m.Recipe.SuccessWcid,
                        m.Recipe.SuccessAmount,
                        m.Recipe.SourceAmount,
                        m.Recipe.TargetAmount,
                        Found: string.Join(",", Teachers(m.Recipe.Id))
                    )
                )
                .OrderBy(g => g.Key.Tier)
                .ThenBy(g => g.Min(m => RecipeBookService.GetRequiredSkill(m.Recipe)))
                .Select(g =>
                {
                    var recipe = g.First().Recipe;
                    var required = RecipeBookService.GetRequiredSkill(recipe);
                    var found = Teachers(recipe.Id);

                    return new PlayerUiRecipeStep(
                        recipe.Id,
                        group.IsTiers ? g.Key.Tier : null,
                        recipe.Skill != 0 && recipe.Skill != (uint)skill ? (int)recipe.Skill : null,
                        required > 0 ? required : null,
                        recipe.ChanceVaries ? true : null,
                        Item(g.SelectMany(m => m.Recipe.Rows.Select(r => r.SourceWcid))),
                        Amount(recipe.SourceAmount),
                        Item(g.SelectMany(m => m.Recipe.Rows.Select(r => r.TargetWcid))),
                        Amount(recipe.TargetAmount),
                        recipe.SuccessWcid != 0 ? Item([recipe.SuccessWcid]) : null,
                        recipe.SuccessWcid != 0 ? Amount(recipe.SuccessAmount) : null,
                        found.Count > 0 ? found : null
                    );
                })
                .ToList();

            var effects = group
                .Members.Select(m => RecipeBookService.GetEffect(m.Recipe, m.TierName, group.IsTiers ? group.Title : null))
                .Where(e => e != null)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            // a single recipe's title says how many it makes ("Frost Arrow x50"), which its step has
            var first = group.Members[0].Recipe;
            var name = !group.IsTiers && first.SuccessWcid != 0 ? getName(first.SuccessWcid) : group.Title;

            entries.Add(new PlayerUiRecipe(name, group.IsApply, effects.Count > 0 ? string.Join("\n", effects) : null, steps));
        }

        var named = entries.SelectMany(e => e.Steps).Where(s => s.Found != null).SelectMany(s => s.Found).ToHashSet();

        var found = foundRecipes
            .Where(f => f.Skill == skill || named.Contains(f.Wcid))
            .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .Select(f => new PlayerUiFoundRecipe(
                f.Wcid,
                f.Name,
                getIcon(f.Wcid).Icon,
                f.Skill != skill ? (int)f.Skill : null,
                f.TraitOnly,
                f.MaxTier >= 0
            ))
            .ToList();

        return new PlayerUiRecipeBook(builtFor, (int)skill, null, entries, items, found, TinkeringGuide.GetBlocks(skill));
    }

    private static uint? Amount(uint amount) => amount > 1 ? amount : null;

    private static ItemIcon GetIcon(uint wcid)
    {
        var weenie = DatabaseManager.World.GetCachedWeenie(wcid);

        return new ItemIcon(
            weenie?.GetProperty(PropertyDataId.Icon) ?? 0,
            weenie?.GetProperty(PropertyDataId.IconUnderlay) ?? 0,
            weenie?.GetProperty(PropertyDataId.IconOverlay) ?? 0
        );
    }
}
