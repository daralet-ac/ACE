using System;
using ACE.Common.Extensions;
using ACE.Database;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Factories.Tables.Wcids;
using ACE.Server.WorldObjects;

namespace ACE.Server.Factories.Tables;

/// <summary>
/// A trophy has a quality (1-10, from its WCID), which sets its value and essence, and a tier (1-7), which is the tier
/// of the creature that dropped it. The tier sets the wield requirement of the gear a crafter makes from the trophy.
/// How far the quality is above or below the tier's usual quality is the trophy's rank: its name prefix, and how
/// lucky that gear's stat rolls are.
/// </summary>
public static class TrophyGrades
{
    public const int MinTier = 1;
    public const int MaxTier = 7;

    /// <summary>
    /// What the usual drop's stat rolls get. A Flawed trophy's get 0, the same as any other quest item.
    /// </summary>
    private static readonly double[] LootQualityModByRank = [0.0, 0.25, 0.6, 1.0, 1.5];

    private static readonly string[] PrefixByRank = ["Flawed ", "", "Superior ", "Exquisite ", "Peerless "];

    /// <summary>
    /// Replaced in tests, which have no world database
    /// </summary>
    internal static Func<uint, Weenie> GetWeenie = wcid => DatabaseManager.World.GetCachedWeenie(wcid);

    private const int MinRank = -1;
    private const int MaxRank = 3;

    /// <summary>
    /// The trophy tier of a creature's loot tier (1-8). Loot tier 1 has no tier of its own, so that no crafter gear
    /// needs less than 125 to wield.
    /// </summary>
    public static int GetTierFromLootTier(int lootTier)
    {
        return Math.Clamp(lootTier - 1, MinTier, MaxTier);
    }

    /// <summary>
    /// The tier a trophy counts as when it doesn't have one: the tier its quality is the usual drop of
    /// </summary>
    public static int GetDefaultTier(int quality)
    {
        return Math.Clamp(quality, MinTier, MaxTier);
    }

    public static int GetWieldDifficulty(int tier)
    {
        return LootGenerationFactory.GetWieldDifficultyPerTier(tier + 1);
    }

    /// <summary>
    /// The character level that jewelry of this tier needs, as it has no attribute requirement
    /// </summary>
    public static int GetRequiredLevel(int tier)
    {
        return LootGenerationFactory.GetRequiredLevelPerTier(tier + 1);
    }

    /// <summary>
    /// -1 (Flawed) to 3 (Peerless), where 0 is the usual drop. Only a quality 10 trophy is ever Peerless.
    /// </summary>
    public static int GetRank(int quality, int tier)
    {
        var maxRank = quality >= TrophyWcids.MaxQuality ? MaxRank : MaxRank - 1;

        return Math.Clamp(quality - tier, MinRank, maxRank);
    }

    public static string GetPrefix(int quality, int tier)
    {
        return PrefixByRank[GetRank(quality, tier) - MinRank];
    }

    public static double GetLootQualityMod(int quality, int tier)
    {
        return LootQualityModByRank[GetRank(quality, tier) - MinRank];
    }

    /// <summary>
    /// True for a trophy itself, but not for its essence, which has a quality too
    /// </summary>
    public static bool IsTrophy(WorldObject wo)
    {
        return wo.TrophyQuality is > 0 && TrophyWcids.ToBaseTrophyWcid(wo.WeenieClassId) != 0;
    }

    /// <summary>
    /// Gives a trophy that has no tier its default one, and names it after its tier and rank. Trophies from before
    /// tiers get both when they load.
    /// </summary>
    public static void Initialize(WorldObject wo)
    {
        if (!IsTrophy(wo))
        {
            return;
        }

        wo.TrophyTier ??= GetDefaultTier(wo.TrophyQuality.Value);
        UpdateName(wo);
    }

    /// <summary>
    /// Sets a dropped trophy's tier, name and icon from the creature that dropped it
    /// </summary>
    /// <param name="lootTier">1-8</param>
    public static void SetSource(WorldObject wo, int lootTier, string creatureName)
    {
        if (!IsTrophy(wo))
        {
            return;
        }

        wo.TrophyTier = GetTierFromLootTier(lootTier);

        // the others don't show it, and would only stop stacking
        if (TrophyCreatureNames.IsNamedAfterCreature(GetPlainName(wo)))
        {
            wo.TrophyCreature = string.IsNullOrWhiteSpace(creatureName) ? null : creatureName.Trim();

            if (TrophyCreatureIcons.GetIconId(GetPlainName(wo), creatureName) is { } iconId)
            {
                wo.IconId = iconId;
            }
        }

        UpdateName(wo);
    }

    /// <summary>
    /// True unless these are trophies from different tiers or creatures, which can't share a stack
    /// </summary>
    public static bool HaveSameSource(WorldObject a, WorldObject b)
    {
        return a.TrophyTier == b.TrophyTier && a.TrophyCreature == b.TrophyCreature;
    }

    /// <summary>
    /// The trophy's name without its prefix or creature, such as Armoredillo Spine
    /// </summary>
    public static string GetPlainName(WorldObject wo)
    {
        // from the weenie, as this trophy's own name may already have been changed
        return RemoveQualityName(GetWeenie(wo.WeenieClassId)?.GetName() ?? wo.Name, wo.TrophyQuality.Value);
    }

    private static void UpdateName(WorldObject wo)
    {
        var name =
            GetPrefix(wo.TrophyQuality.Value, wo.TrophyTier.Value)
            + TrophyCreatureNames.Get(GetPlainName(wo), wo.TrophyCreature);

        if (wo.Name != name)
        {
            wo.Name = name;
        }

        // the weenie's plural has its quality's name in it
        if (wo.PluralName != null)
        {
            var pluralName = name.Pluralize();
            if (wo.PluralName != pluralName)
            {
                wo.PluralName = pluralName;
            }
        }
    }

    /// <summary>
    /// A trophy's name with its quality word instead of its rank, for essences, which only depend on the quality
    /// </summary>
    public static string GetNameWithQuality(WorldObject wo)
    {
        if (!IsTrophy(wo))
        {
            return wo.Name;
        }

        return $"{LootGenerationFactory.GetTrophyQualityName(wo.TrophyQuality.Value)} {GetPlainName(wo)}";
    }

    private static string RemoveQualityName(string name, int quality)
    {
        var qualityName = LootGenerationFactory.GetTrophyQualityName(quality) + " ";

        return name != null && name.StartsWith(qualityName, StringComparison.Ordinal) ? name[qualityName.Length..] : name;
    }

    /// <summary>
    /// Which item a crafter gives for a trophy. Their rows name an item per quality, and each family's items sit
    /// together in ten WCIDs, the first being the one from below tier 1, that needs 50 (or level 1) to wield. This picks the family's item for the
    /// trophy's tier instead, or its best one if it has none that high. Anything else is returned as it is.
    /// </summary>
    public static uint GetGearWcid(uint wcid, int tier, Func<uint, Weenie> getWeenie)
    {
        if (!IsTieredGear(getWeenie(wcid)))
        {
            return wcid;
        }

        var familyWcid = wcid - wcid % 10;

        for (var gearTier = Math.Clamp(tier, MinTier, MaxTier); gearTier >= MinTier; gearTier--)
        {
            var weenie = getWeenie(familyWcid + (uint)gearTier);

            if (IsTieredGear(weenie) && weenie.GetProperty(PropertyInt.WieldDifficulty) == GetRequirement(weenie, gearTier))
            {
                return weenie.WeenieClassId;
            }
        }

        return wcid;
    }

    private static int GetRequirement(Weenie weenie, int tier)
    {
        return weenie.GetProperty(PropertyInt.WieldRequirements) == (int)WieldRequirement.Level
            ? GetRequiredLevel(tier)
            : GetWieldDifficulty(tier);
    }

    private static bool IsTieredGear(Weenie weenie)
    {
        return weenie != null
            && (weenie.GetProperty(PropertyBool.TrophyGear) ?? false)
            && weenie.GetProperty(PropertyInt.WieldDifficulty) != null;
    }

    /// <summary>
    /// Sets up gear made from a trophy, before it rolls: its luck and name follow the trophy's rank, and its value and
    /// property ratings are those of <paramref name="qualityWeenie"/>, the item the crafter's row names for the quality.
    /// </summary>
    public static void ApplyToGear(WorldObject gear, Weenie qualityWeenie, int quality, int tier)
    {
        if (!(gear.GetProperty(PropertyBool.TrophyGear) ?? false))
        {
            return;
        }

        gear.LootQualityMod = GetLootQualityMod(quality, tier);

        // these weenies are still named for a quality
        for (var i = TrophyWcids.MinQuality; i <= TrophyWcids.MaxQuality; i++)
        {
            var baseName = RemoveQualityName(gear.Name, i);
            if (baseName != gear.Name)
            {
                gear.Name = GetPrefix(quality, tier) + baseName;
                break;
            }
        }

        if (qualityWeenie.GetProperty(PropertyInt.Value) is { } value)
        {
            gear.Value = value;
        }

        foreach (var rating in Jewel.JewelTypeToMaterial.Keys)
        {
            if (gear.GetProperty(rating) != null && qualityWeenie.GetProperty(rating) is { } amount)
            {
                gear.SetProperty(rating, amount);
            }
        }
    }
}
