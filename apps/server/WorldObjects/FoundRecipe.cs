using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ACE.Common;
using ACE.Database;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Managers;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.WorldObjects;

/// <summary>
/// A found recipe's rare extra, rolled when the item is made
/// </summary>
public enum FoundRecipeTrait
{
    None = 0,

    /// <summary>
    /// One more item per craft
    /// </summary>
    Bountiful = 1,

    /// <summary>
    /// Costs fewer units (item crafts, Phase 5)
    /// </summary>
    Thrifty = 2,

    /// <summary>
    /// A treatment lasts 90 minutes instead of 60 (item crafts, Phase 5)
    /// </summary>
    Enduring = 3,
}

/// <summary>
/// What a player knows of a found recipe: the quality and trait of the copy they learned
/// </summary>
public readonly record struct LearnedRecipe(int Quality, FoundRecipeTrait Trait);

/// <summary>
/// A found recipe as the world database defines it
/// </summary>
public class FoundRecipeInfo
{
    public uint Wcid { get; init; }
    public string Name { get; init; } = "";
    public Skill Skill { get; init; }
    public int MinTier { get; init; } = 1;
    public int MaxTier { get; init; } = 8;
    public HashSet<uint> RecipeIds { get; init; } = new();
}

/// <summary>
/// A recipe item that drops from humanoids and chests. Using it teaches its recipes for good: the player gets a quest stamp
/// LearnedRecipe_&lt;wcid&gt; whose count holds the quality and trait. Until then, the recipes it teaches refuse the player.
/// </summary>
public class FoundRecipe : WorldObject
{
    public const int MinQuality = 1;
    public const int MaxQuality = 100;

    public int? Quality
    {
        get => GetProperty(PropertyInt.FoundRecipeQuality);
        set
        {
            if (value == null)
            {
                RemoveProperty(PropertyInt.FoundRecipeQuality);
            }
            else
            {
                SetProperty(PropertyInt.FoundRecipeQuality, value.Value);
            }
        }
    }

    public FoundRecipeTrait Trait
    {
        get => (FoundRecipeTrait)(GetProperty(PropertyInt.FoundRecipeTrait) ?? 0);
        set
        {
            if (value == FoundRecipeTrait.None)
            {
                RemoveProperty(PropertyInt.FoundRecipeTrait);
            }
            else
            {
                SetProperty(PropertyInt.FoundRecipeTrait, (int)value);
            }
        }
    }

    public Skill TeachesSkill => (Skill)(GetProperty(PropertyInt.FoundRecipeSkill) ?? 0);

    /// <summary>
    /// A new biota be created taking all of its values from weenie. Every new copy rolls its quality and trait.
    /// </summary>
    public FoundRecipe(Weenie weenie, ObjectGuid guid)
        : base(weenie, guid)
    {
        SetEphemeralValues();

        if (Quality == null)
        {
            Quality = ThreadSafeRandom.Next(MinQuality, MaxQuality);
            Trait = RollTrait(ThreadSafeRandom.Next(0.0f, 1.0f), ThreadSafeRandom.Next(1, 3), PropertyManager.GetDouble("found_recipe_trait_chance").Item);
        }
    }

    /// <summary>
    /// Restore a WorldObject from the database.
    /// </summary>
    public FoundRecipe(Biota biota)
        : base(biota)
    {
        SetEphemeralValues();
    }

    private void SetEphemeralValues() { }

    public static FoundRecipeTrait RollTrait(double roll, int which, double chance)
    {
        return roll < chance ? (FoundRecipeTrait)Math.Clamp(which, 1, 3) : FoundRecipeTrait.None;
    }

    public static string QuestName(uint wcid)
    {
        return $"LearnedRecipe_{wcid}";
    }

    /// <summary>
    /// The stamp's count: trait in the thousands, quality below
    /// </summary>
    public static int Encode(int quality, FoundRecipeTrait trait)
    {
        return (int)trait * 1000 + Math.Clamp(quality, MinQuality, MaxQuality);
    }

    public static LearnedRecipe? Decode(int value)
    {
        if (value <= 0)
        {
            return null;
        }

        return new LearnedRecipe(Math.Clamp(value % 1000, MinQuality, MaxQuality), (FoundRecipeTrait)(value / 1000));
    }

    public static string Describe(LearnedRecipe learned)
    {
        return learned.Trait == FoundRecipeTrait.None
            ? $"quality {learned.Quality}"
            : $"quality {learned.Quality}, {learned.Trait}";
    }

    /// <summary>
    /// How many items a Cooking or Alchemy craft makes: the recipe's amount times 1 + quality/100, the fraction rolled
    /// (quality 60 makes 1, and a second 60% of the time), plus one for Bountiful.
    /// </summary>
    public static uint GetYield(uint amount, LearnedRecipe learned, double roll)
    {
        var exact = amount * (1.0 + learned.Quality / 100.0);
        var made = (uint)Math.Floor(exact);

        if (roll < exact - made)
        {
            made++;
        }

        if (learned.Trait == FoundRecipeTrait.Bountiful)
        {
            made++;
        }

        return made;
    }

    /// <summary>
    /// Reads the recipe list: IDs separated by commas, spaces or new lines, and ranges like 10012-10015
    /// </summary>
    public static HashSet<uint> ParseRecipeIds(string text)
    {
        var ids = new HashSet<uint>();

        if (string.IsNullOrWhiteSpace(text))
        {
            return ids;
        }

        foreach (var part in text.Split(new[] { ',', ' ', '\n', '\r', '\t', ';' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var dash = part.IndexOf('-');

            if (dash > 0 && uint.TryParse(part[..dash], out var from) && uint.TryParse(part[(dash + 1)..], out var to) && to >= from)
            {
                for (var id = from; id <= to; id++)
                {
                    ids.Add(id);
                }
            }
            else if (uint.TryParse(part, out var id))
            {
                ids.Add(id);
            }
        }

        return ids;
    }

    public override void ActOnUse(WorldObject activator)
    {
        ActOnUse(activator, false);
    }

    public void ActOnUse(WorldObject activator, bool confirmed)
    {
        if (activator is not Player player)
        {
            return;
        }

        if (player.IsBusy || player.Teleporting)
        {
            player.SendWeenieError(WeenieError.YoureTooBusy);
            return;
        }

        if (player.FindObject(Guid.Full, Player.SearchLocations.MyInventory) == null)
        {
            player.SendTransientError($"The {Name} must be in your pack to learn it.");
            return;
        }

        var skill = TeachesSkill;
        var creatureSkill = player.GetCreatureSkill(skill, false);
        var skillName = RecipeBookService.GetSkillName(skill);

        if (creatureSkill == null || creatureSkill.AdvancementClass < SkillAdvancementClass.Trained)
        {
            player.SendTransientError($"You must be trained in {skillName} to learn this.");
            return;
        }

        var learned = new LearnedRecipe(Quality ?? MinQuality, Trait);
        var known = FoundRecipeRegistry.GetLearned(player, WeenieClassId);

        if (known != null && !confirmed)
        {
            var question = $"You already know {Name} at {Describe(known.Value)}. This one is {Describe(learned)}, and replaces it.";
            var confirm = new Confirmation_Custom(player.Guid, () => ActOnUse(activator, true));

            if (!player.ConfirmationManager.EnqueueSend(confirm, question))
            {
                player.SendWeenieError(WeenieError.ConfirmationInProgress);
            }

            return;
        }

        if (!player.TryConsumeFromInventoryWithNetworking(this, 1))
        {
            return;
        }

        player.QuestManager.SetQuestValue(QuestName(WeenieClassId), Encode(learned.Quality, learned.Trait));

        player.Session.Network.EnqueueSend(
            new GameMessageSystemChat($"You learn {Name} ({Describe(learned)}). The {skillName} Recipe Book lists what you know.", ChatMessageType.Craft)
        );
    }

    /// <summary>
    /// The appraisal line: the quality and trait this copy teaches
    /// </summary>
    public static string GetAppraisalText(WorldObject wo)
    {
        if (wo is not FoundRecipe recipe || recipe.Quality == null)
        {
            return "";
        }

        var sb = new StringBuilder();
        sb.Append($"Quality: {recipe.Quality} of {MaxQuality}\n");

        if (recipe.Trait != FoundRecipeTrait.None)
        {
            sb.Append($"Trait: {recipe.Trait} ({GetTraitText(recipe.Trait)})\n");
        }

        return sb.ToString();
    }

    public static string GetTraitText(FoundRecipeTrait trait)
    {
        return trait switch
        {
            FoundRecipeTrait.Bountiful => "one more per craft",
            FoundRecipeTrait.Thrifty => "costs fewer units",
            FoundRecipeTrait.Enduring => "treatments last 90 minutes",
            _ => "",
        };
    }
}

/// <summary>
/// Which recipes need a found recipe, built from the FoundRecipe weenies the first time it's asked
/// </summary>
public static class FoundRecipeRegistry
{
    private static readonly object Lock = new();
    private static Dictionary<uint, FoundRecipeInfo> items;
    private static Dictionary<uint, List<FoundRecipeInfo>> byRecipe;

    public static IReadOnlyCollection<FoundRecipeInfo> Items
    {
        get
        {
            EnsureLoaded();
            return items.Values;
        }
    }

    public static void ClearCache()
    {
        lock (Lock)
        {
            items = null;
            byRecipe = null;
        }
    }

    /// <summary>
    /// Replaces the registry's contents (tests, and the database load)
    /// </summary>
    public static void Load(IEnumerable<FoundRecipeInfo> infos)
    {
        var newItems = new Dictionary<uint, FoundRecipeInfo>();
        var newByRecipe = new Dictionary<uint, List<FoundRecipeInfo>>();

        foreach (var info in infos)
        {
            newItems[info.Wcid] = info;

            foreach (var recipeId in info.RecipeIds)
            {
                if (!newByRecipe.TryGetValue(recipeId, out var list))
                {
                    list = new List<FoundRecipeInfo>();
                    newByRecipe[recipeId] = list;
                }

                list.Add(info);
            }
        }

        lock (Lock)
        {
            items = newItems;
            byRecipe = newByRecipe;
        }
    }

    private static void EnsureLoaded()
    {
        if (items != null)
        {
            return;
        }

        var infos = new List<FoundRecipeInfo>();

        foreach (var wcid in DatabaseManager.World.GetWeenieClassIdsByType(WeenieType.FoundRecipe))
        {
            var weenie = DatabaseManager.World.GetCachedWeenie(wcid);

            if (weenie == null)
            {
                continue;
            }

            infos.Add(
                new FoundRecipeInfo
                {
                    Wcid = wcid,
                    Name = weenie.GetProperty(PropertyString.Name) ?? $"#{wcid}",
                    Skill = (Skill)(weenie.GetProperty(PropertyInt.FoundRecipeSkill) ?? 0),
                    MinTier = weenie.GetProperty(PropertyInt.FoundRecipeMinTier) ?? 1,
                    MaxTier = weenie.GetProperty(PropertyInt.FoundRecipeMaxTier) ?? 8,
                    RecipeIds = FoundRecipe.ParseRecipeIds(weenie.GetProperty(PropertyString.FoundRecipeRecipes)),
                }
            );
        }

        Load(infos);
    }

    /// <summary>
    /// The found recipes that teach this recipe; empty when it needs none
    /// </summary>
    public static IReadOnlyList<FoundRecipeInfo> GetTeachers(uint recipeId)
    {
        EnsureLoaded();
        return byRecipe.TryGetValue(recipeId, out var list) ? list : Array.Empty<FoundRecipeInfo>();
    }

    public static LearnedRecipe? GetLearned(Player player, uint wcid)
    {
        return FoundRecipe.Decode(player.QuestManager.GetCurrentSolves(FoundRecipe.QuestName(wcid)));
    }

    /// <summary>
    /// The best copy the player knows among the found recipes that teach this recipe (the highest yield),
    /// or null if they know none. A recipe that needs no found recipe is never "known" this way.
    /// </summary>
    public static LearnedRecipe? GetBestFor(uint recipeId, Func<uint, LearnedRecipe?> learnedOf)
    {
        LearnedRecipe? best = null;

        foreach (var teacher in GetTeachers(recipeId))
        {
            var learned = learnedOf(teacher.Wcid);

            if (learned == null)
            {
                continue;
            }

            if (best == null || Score(learned.Value) > Score(best.Value))
            {
                best = learned;
            }
        }

        return best;
    }

    private static int Score(LearnedRecipe learned)
    {
        return learned.Quality + (learned.Trait == FoundRecipeTrait.Bountiful ? 100 : 0);
    }

    /// <summary>
    /// True if the recipe needs no found recipe, or the player knows one that teaches it
    /// </summary>
    public static bool CanMake(uint recipeId, Func<uint, LearnedRecipe?> learnedOf)
    {
        return GetTeachers(recipeId).Count == 0 || GetBestFor(recipeId, learnedOf) != null;
    }

    public static bool CanMake(Player player, uint recipeId)
    {
        return CanMake(recipeId, wcid => GetLearned(player, wcid));
    }

    /// <summary>
    /// The refusal for a recipe the player hasn't learned: which found recipes teach it
    /// </summary>
    public static string GetRefusal(uint recipeId)
    {
        var names = GetTeachers(recipeId).Select(t => t.Name).Distinct().OrderBy(n => n).ToList();

        var list = names.Count switch
        {
            0 => "",
            1 => names[0],
            _ => string.Join(", ", names.Take(names.Count - 1)) + " or " + names[^1],
        };

        return $"You don't know how to make that yet. It's taught by a found recipe: {list}.";
    }

    /// <summary>
    /// How many items a successful craft makes for this player: more with a learned found recipe, when the item stacks
    /// </summary>
    public static uint GetYield(Player player, uint recipeId, uint amount, bool stackable)
    {
        if (amount == 0 || !stackable)
        {
            return amount;
        }

        var best = GetBestFor(recipeId, wcid => GetLearned(player, wcid));

        return best == null ? amount : FoundRecipe.GetYield(amount, best.Value, ThreadSafeRandom.Next(0.0f, 1.0f));
    }

    /// <summary>
    /// Picks a found recipe that drops at this tier, or null if none does
    /// </summary>
    public static FoundRecipeInfo RollDrop(int tier, Func<int, int> pick)
    {
        var pool = Items.Where(i => tier >= i.MinTier && tier <= i.MaxTier).OrderBy(i => i.Wcid).ToList();

        return pool.Count == 0 ? null : pool[Math.Clamp(pick(pool.Count), 0, pool.Count - 1)];
    }

    /// <summary>
    /// Makes a found recipe of this tier, or null
    /// </summary>
    public static WorldObject CreateDrop(int tier)
    {
        var info = RollDrop(tier, count => ThreadSafeRandom.Next(0, count - 1));

        return info == null ? null : Factories.WorldObjectFactory.CreateNewWorldObject(info.Wcid);
    }

    /// <summary>
    /// The found recipes of a skill that the player knows, by name
    /// </summary>
    public static List<(FoundRecipeInfo Info, LearnedRecipe Learned)> GetKnown(Player player, Skill skill)
    {
        var known = new List<(FoundRecipeInfo, LearnedRecipe)>();

        foreach (var info in Items.Where(i => i.Skill == skill).OrderBy(i => i.Name))
        {
            var learned = GetLearned(player, info.Wcid);

            if (learned != null)
            {
                known.Add((info, learned.Value));
            }
        }

        return known;
    }

    /// <summary>
    /// A Gem of Forgetfulness for the skill: every found recipe of that skill is forgotten
    /// </summary>
    public static int Forget(Player player, Skill skill)
    {
        var count = 0;

        foreach (var info in Items.Where(i => i.Skill == skill))
        {
            if (GetLearned(player, info.Wcid) != null)
            {
                player.QuestManager.Erase(FoundRecipe.QuestName(info.Wcid));
                count++;
            }
        }

        return count;
    }
}
