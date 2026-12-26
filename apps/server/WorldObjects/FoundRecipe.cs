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
using ACE.Server.Entity.PlayerUi;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.Managers;

namespace ACE.Server.WorldObjects;

/// <summary>
/// What a found recipe teaches on top of the recipes themselves. Every copy rolls one; its quality sets the strength:
/// half of the quality, as a percent (quality 60 is 30%).
/// </summary>
public enum FoundRecipeTrait
{
    None = 0,

    /// <summary>
    /// A chance to make one more item
    /// </summary>
    Bountiful = 1,

    /// <summary>
    /// A chance that an ingredient isn't used up
    /// </summary>
    Thrifty = 2,

    /// <summary>
    /// Removes part of the chance to fail
    /// </summary>
    Deft = 3,
}

/// <summary>
/// A found recipe's quality band, shown by its parchment: Common 1-40, Superior 41-70, Exquisite 71-90, Masterwork 91-100
/// </summary>
public enum FoundRecipeBand
{
    Common,
    Superior,
    Exquisite,
    Masterwork,
}

/// <summary>
/// What a player knows of a found recipe: the best quality they've learned in each trait, 0 for none.
/// Every trait they've learned applies.
/// </summary>
public readonly record struct LearnedRecipe(int Bountiful, int Thrifty, int Deft)
{
    public static readonly FoundRecipeTrait[] Traits = { FoundRecipeTrait.Bountiful, FoundRecipeTrait.Thrifty, FoundRecipeTrait.Deft };

    public bool IsEmpty => Bountiful == 0 && Thrifty == 0 && Deft == 0;

    public int Get(FoundRecipeTrait trait)
    {
        return trait switch
        {
            FoundRecipeTrait.Bountiful => Bountiful,
            FoundRecipeTrait.Thrifty => Thrifty,
            FoundRecipeTrait.Deft => Deft,
            _ => 0,
        };
    }

    public LearnedRecipe With(FoundRecipeTrait trait, int quality)
    {
        return trait switch
        {
            FoundRecipeTrait.Bountiful => this with { Bountiful = quality },
            FoundRecipeTrait.Thrifty => this with { Thrifty = quality },
            FoundRecipeTrait.Deft => this with { Deft = quality },
            _ => this,
        };
    }

    /// <summary>
    /// The best of both, trait by trait
    /// </summary>
    public LearnedRecipe Merge(LearnedRecipe other)
    {
        return new LearnedRecipe(
            Math.Max(Bountiful, other.Bountiful),
            Math.Max(Thrifty, other.Thrifty),
            Math.Max(Deft, other.Deft)
        );
    }
}

/// <summary>
/// A found recipe as the world database defines it
/// </summary>
public class FoundRecipeInfo
{
    public uint Wcid { get; init; }
    public string Name { get; init; } = "";
    public Skill Skill { get; init; }
    public int MinTier { get; init; } = 0;
    public int MaxTier { get; init; } = 7;

    /// <summary>
    /// Only teaches traits: its recipes need no found recipe, and learning it improves them
    /// </summary>
    public bool TraitOnly { get; init; }
    public HashSet<uint> RecipeIds { get; init; } = new();
}

/// <summary>
/// A recipe item that drops from humanoids and chests. Using it teaches its recipes for good: the player gets a quest stamp
/// LearnedRecipe_&lt;wcid&gt; whose count holds the quality of each trait they've learned from it. Until then, the recipes
/// it teaches refuse the player.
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
            Quality = RollQuality(ThreadSafeRandom.Next(0.0f, 1.0f));
        }

        if (Trait == FoundRecipeTrait.None)
        {
            Trait = (FoundRecipeTrait)ThreadSafeRandom.Next(1, 3);
        }

        SetQualityIcon();
    }

    /// <summary>
    /// Restore a WorldObject from the database.
    /// </summary>
    public FoundRecipe(Biota biota)
        : base(biota)
    {
        SetEphemeralValues();

        // copies made before every copy had a trait get one now
        if (Trait == FoundRecipeTrait.None)
        {
            Trait = (FoundRecipeTrait)ThreadSafeRandom.Next(1, 3);
        }

        RefreshFromWeenie();
        SetQualityIcon();
    }

    /// <summary>
    /// A copy keeps the text and icons it was made with, so an older copy takes the current ones from its weenie
    /// </summary>
    private void RefreshFromWeenie()
    {
        var weenie = DatabaseManager.World.GetCachedWeenie(WeenieClassId);

        if (weenie == null)
        {
            return;
        }

        var use = weenie.GetProperty(PropertyString.Use);

        if (use != null && use != GetProperty(PropertyString.Use))
        {
            SetProperty(PropertyString.Use, use);
        }

        foreach (
            var did in new[]
            {
                PropertyDataId.Icon,
                PropertyDataId.FoundRecipeSuperiorIcon,
                PropertyDataId.FoundRecipeExquisiteIcon,
                PropertyDataId.FoundRecipeMasterworkIcon,
            }
        )
        {
            var value = weenie.GetProperty(did);

            if (value != null && value != GetProperty(did))
            {
                SetProperty(did, value.Value);
            }
        }
    }

    private void SetEphemeralValues() { }

    /// <summary>
    /// The quality from a 0-1 roll, squared like loot rolls so high qualities are rare:
    /// Common 63%, Superior 20%, Exquisite 11%, Masterwork 5%
    /// </summary>
    public static int RollQuality(double roll)
    {
        return RollQuality(roll, MaxQuality);
    }

    /// <summary>
    /// The quality under a ceiling: the same squared roll, scaled so the best result is the ceiling
    /// </summary>
    public static int RollQuality(double roll, int ceiling)
    {
        return Math.Clamp((int)Math.Ceiling(Math.Clamp(ceiling, MinQuality, MaxQuality) * roll * roll), MinQuality, MaxQuality);
    }

    /// <summary>
    /// The best quality a found recipe dropped at this loot tier can have: 100 at tier 7, step lower for each tier below
    /// </summary>
    public static int GetQualityCeiling(int tier, long step)
    {
        return Math.Clamp(MaxQuality - (int)Math.Max(0, step) * (7 - Math.Clamp(tier, 0, 7)), MinQuality, MaxQuality);
    }

    /// <summary>
    /// Rolls this copy's quality again under the ceiling of the tier it dropped at
    /// </summary>
    public void RollQualityForTier(int tier)
    {
        var step = PropertyManager.GetLong("found_recipe_quality_tier_step").Item;
        Quality = RollQuality(ThreadSafeRandom.Next(0.0f, 1.0f), GetQualityCeiling(tier, step));
        SetQualityIcon();
    }

    public static FoundRecipeBand GetBand(int quality)
    {
        if (quality >= 91)
        {
            return FoundRecipeBand.Masterwork;
        }

        if (quality >= 71)
        {
            return FoundRecipeBand.Exquisite;
        }

        if (quality >= 41)
        {
            return FoundRecipeBand.Superior;
        }

        return FoundRecipeBand.Common;
    }

    /// <summary>
    /// The parchment shows the quality band: Common is the weenie's own icon, the others come from its DIDs
    /// </summary>
    private void SetQualityIcon()
    {
        var icon = GetBand(Quality ?? MinQuality) switch
        {
            FoundRecipeBand.Masterwork => GetProperty(PropertyDataId.FoundRecipeMasterworkIcon),
            FoundRecipeBand.Exquisite => GetProperty(PropertyDataId.FoundRecipeExquisiteIcon),
            FoundRecipeBand.Superior => GetProperty(PropertyDataId.FoundRecipeSuperiorIcon),
            _ => null,
        };

        // a Common copy shows the weenie's own parchment
        icon ??= DatabaseManager.World.GetCachedWeenie(WeenieClassId)?.GetProperty(PropertyDataId.Icon);

        if (icon != null)
        {
            IconId = icon.Value;
        }
    }

    /// <summary>
    /// A trait's strength at this quality, 0 to 0.5: half the quality as a percent
    /// </summary>
    public static double GetStrength(int quality)
    {
        return Math.Clamp(quality, 0, MaxQuality) / 200.0;
    }

    public static string QuestName(uint wcid)
    {
        return $"LearnedRecipe_{wcid}";
    }

    /// <summary>
    /// Marks a stamp in the trait format. Stamps without it are from before traits: trait * 1000 + quality.
    /// </summary>
    public const int StampFormat = 1 << 21;

    /// <summary>
    /// The stamp's count: each trait's quality in 7 bits (Bountiful, then Thrifty, then Deft), plus StampFormat
    /// </summary>
    public static int Encode(LearnedRecipe learned)
    {
        static int Q(int q) => Math.Clamp(q, 0, MaxQuality);

        return StampFormat | Q(learned.Bountiful) | Q(learned.Thrifty) << 7 | Q(learned.Deft) << 14;
    }

    /// <summary>
    /// What a stamp says the player knows: null if they don't know it. Knowing it with no trait yet is possible
    /// (stamps from before traits), and still opens its recipes.
    /// </summary>
    public static LearnedRecipe? Decode(int value)
    {
        if (value <= 0)
        {
            return null;
        }

        if ((value & StampFormat) == 0)
        {
            // before traits: the old quality carries over to the old trait (Bountiful or Thrifty), otherwise no trait
            var oldTrait = (FoundRecipeTrait)(value / 1000);
            var oldQuality = Math.Clamp(value % 1000, 0, MaxQuality);

            return oldTrait is FoundRecipeTrait.Bountiful or FoundRecipeTrait.Thrifty
                ? default(LearnedRecipe).With(oldTrait, oldQuality)
                : default(LearnedRecipe);
        }

        static int Q(int v) => Math.Min(v & 0x7F, MaxQuality);

        return new LearnedRecipe(Q(value), Q(value >> 7), Q(value >> 14));
    }

    /// <summary>
    /// One trait and its effect: "Bountiful 60 (30% chance of one more)"
    /// </summary>
    public static string Describe(FoundRecipeTrait trait, int quality)
    {
        var percent = (int)Math.Round(GetStrength(quality) * 100);

        return trait switch
        {
            FoundRecipeTrait.Bountiful => $"Bountiful {quality} ({percent}% chance of one more)",
            FoundRecipeTrait.Thrifty => $"Thrifty {quality} ({percent}% chance an ingredient isn't used up)",
            FoundRecipeTrait.Deft => $"Deft {quality} ({percent}% less chance to fail)",
            _ => "",
        };
    }

    /// <summary>
    /// Every trait the player knows, short: "Bountiful 60, Deft 12"
    /// </summary>
    public static string Describe(LearnedRecipe learned)
    {
        var parts = LearnedRecipe.Traits.Where(t => learned.Get(t) > 0).Select(t => $"{t} {learned.Get(t)}").ToList();

        return parts.Count == 0 ? "no trait yet" : string.Join(", ", parts);
    }

    /// <summary>
    /// Deft: removes its share of the chance to fail
    /// </summary>
    public static double ApplyDeft(double successChance, LearnedRecipe? learned)
    {
        if (learned == null || learned.Value.Deft == 0 || successChance >= 1.0)
        {
            return successChance;
        }

        return successChance + (1.0 - successChance) * GetStrength(learned.Value.Deft);
    }

    /// <summary>
    /// Bountiful: one more item when the roll is under its strength
    /// </summary>
    public static uint ApplyBountiful(uint amount, LearnedRecipe? learned, double roll)
    {
        if (amount == 0 || learned == null || roll >= GetStrength(learned.Value.Bountiful))
        {
            return amount;
        }

        return amount + 1;
    }

    /// <summary>
    /// Thrifty: an ingredient that would be used up is kept when the roll is under its strength
    /// </summary>
    public static bool SavedByThrift(LearnedRecipe? learned, double roll)
    {
        return learned != null && roll < GetStrength(learned.Value.Thrifty);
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

    /// <summary>
    /// What learning this copy would leave the player knowing, or null when it adds nothing
    /// </summary>
    public static LearnedRecipe? Learn(LearnedRecipe? known, FoundRecipeTrait trait, int quality)
    {
        var current = known ?? default;

        if (trait == FoundRecipeTrait.None || current.Get(trait) >= quality)
        {
            return null;
        }

        return current.With(trait, quality);
    }

    public override void ActOnUse(WorldObject activator)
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

        var quality = Quality ?? MinQuality;
        var known = FoundRecipeRegistry.GetLearned(player, WeenieClassId);
        var learned = Learn(known, Trait, quality);

        if (learned == null)
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"You already know {Name} with {Trait} {known?.Get(Trait) ?? 0}. This one teaches nothing new; keep it to trade.",
                    ChatMessageType.Craft
                )
            );
            return;
        }

        if (!player.TryConsumeFromInventoryWithNetworking(this, 1))
        {
            return;
        }

        player.QuestManager.SetQuestValue(QuestName(WeenieClassId), Encode(learned.Value));

        player.Session.Network.EnqueueSend(
            new GameMessageSystemChat(
                $"You learn {Name}: {Describe(Trait, quality)}. The {skillName} Recipe Book lists what you know.",
                ChatMessageType.Craft
            )
        );
    }

    /// <summary>
    /// The appraisal lines: the quality, its band, and the trait it teaches
    /// </summary>
    public static string GetAppraisalText(WorldObject wo)
    {
        if (wo is not FoundRecipe recipe || recipe.Quality == null)
        {
            return "";
        }

        var sb = new StringBuilder();
        sb.Append($"Quality: {recipe.Quality} of {MaxQuality} ({GetBand(recipe.Quality.Value)})\n");

        if (recipe.Trait != FoundRecipeTrait.None)
        {
            sb.Append($"Teaches: {Describe(recipe.Trait, recipe.Quality.Value)}\n");
        }

        return sb.ToString();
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

        PlayerUiRecipeData.ClearCache();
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
                    MinTier = weenie.GetProperty(PropertyInt.FoundRecipeMinTier) ?? 0,
                    MaxTier = weenie.GetProperty(PropertyInt.FoundRecipeMaxTier) ?? 7,
                    RecipeIds = FoundRecipe.ParseRecipeIds(weenie.GetProperty(PropertyString.FoundRecipeRecipes)),
                    TraitOnly = weenie.GetProperty(PropertyBool.FoundRecipeTraitOnly) ?? false,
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
    /// Everything the player knows that applies to this recipe: each trait at its best among the found recipes that
    /// teach it. Null if they know none of them. A recipe that needs no found recipe is never "known" this way.
    /// </summary>
    public static LearnedRecipe? GetCombined(uint recipeId, Func<uint, LearnedRecipe?> learnedOf)
    {
        LearnedRecipe? combined = null;

        foreach (var teacher in GetTeachers(recipeId))
        {
            var learned = learnedOf(teacher.Wcid);

            if (learned != null)
            {
                combined = combined == null ? learned : combined.Value.Merge(learned.Value);
            }
        }

        return combined;
    }

    public static LearnedRecipe? GetCombined(Player player, uint recipeId)
    {
        return GetCombined(recipeId, wcid => GetLearned(player, wcid));
    }

    /// <summary>
    /// The found recipes a player must know one of to make this recipe: every teacher except trait-only ones
    /// </summary>
    public static List<FoundRecipeInfo> GetGates(uint recipeId)
    {
        return GetTeachers(recipeId).Where(t => !t.TraitOnly).ToList();
    }

    /// <summary>
    /// True if the recipe needs no found recipe, or the player knows one that teaches it. Trait-only found recipes don't
    /// gate: a recipe they alone teach is open to everyone.
    /// </summary>
    public static bool CanMake(uint recipeId, Func<uint, LearnedRecipe?> learnedOf)
    {
        var gates = GetGates(recipeId);
        return gates.Count == 0 || gates.Any(g => learnedOf(g.Wcid) != null);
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
        var names = GetGates(recipeId).Select(t => t.Name).Distinct().OrderBy(n => n).ToList();

        var list = names.Count switch
        {
            0 => "",
            1 => names[0],
            _ => string.Join(", ", names.Take(names.Count - 1)) + " or " + names[^1],
        };

        return $"You don't know how to make that yet. It's taught by a found recipe: {list}.";
    }

    /// <summary>
    /// Picks a found recipe that drops at this tier, or null if none does
    /// </summary>
    public static FoundRecipeInfo RollDrop(int tier, Func<int, int> pick)
    {
        // a found recipe with MaxTier -1 is kept but never drops (Gems of Protection, until they have a use)
        var pool = Items.Where(i => i.MaxTier >= 0 && tier >= i.MinTier && tier <= i.MaxTier).OrderBy(i => i.Wcid).ToList();

        return pool.Count == 0 ? null : pool[Math.Clamp(pick(pool.Count), 0, pool.Count - 1)];
    }

    /// <summary>
    /// Makes a found recipe of this tier, or null
    /// </summary>
    public static WorldObject CreateDrop(int tier)
    {
        var info = RollDrop(tier, count => ThreadSafeRandom.Next(0, count - 1));

        if (info == null)
        {
            return null;
        }

        var wo = Factories.WorldObjectFactory.CreateNewWorldObject(info.Wcid);

        // a drop's quality is capped by its tier, so good copies come from high areas
        if (wo is FoundRecipe recipe)
        {
            recipe.RollQualityForTier(tier);
        }

        return wo;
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
