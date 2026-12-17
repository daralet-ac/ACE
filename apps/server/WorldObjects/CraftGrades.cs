using System.Collections.Generic;
using ACE.Database;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;

namespace ACE.Server.WorldObjects;

/// <summary>
/// The tradeable crafts come in seven grades, one per crafting material tier, that cap the wield requirement of the
/// item they go on: plain, Refined, Superior, Superb, Exquisite, Grand and Masterwork. The four older WCIDs are grades
/// 1, 3, 5 and 7. Grades were renamed before (from Poor, plain, Quality and Exquisite), so an item made before a rename
/// takes its weenie's current name when it loads.
/// </summary>
public static class CraftGrades
{
    /// <summary>
    /// The first of each craft's four older WCIDs (grades 1, 3, 5 and 7). Grades 2, 4 and 6 of craft i are
    /// 1052716 + 3i onwards.
    /// </summary>
    private static readonly uint[] FirstWcids =
    {
        1052540, // Armor Padding
        1052561, // Woven Bandage
        1052568, // Armor Reinforcement
        1052572, // Sharpening Stone
        1052576, // Weight Stone
        1052580, // Arcane Weave
        1052584, // Arcane Oil
        1052588, // Balanced Grip
        1052592, // Weighted Grip
        1052596, // Lacquer
        1052624, // Tempering Compound
        1052628, // Hide Dubbin
        1052632, // Fur Lining
    };

    private const uint FirstNewGradeWcid = 1052716;

    public const int GradeCount = 7;

    /// <summary>
    /// The WCIDs of one craft's seven grades, lowest first
    /// </summary>
    public static uint[] GetGradeWcids(int craft)
    {
        var first = FirstWcids[craft];
        var firstNew = FirstNewGradeWcid + 3 * (uint)craft;

        return new[] { first, firstNew, first + 1, firstNew + 1, first + 2, firstNew + 2, first + 3 };
    }

    private static readonly HashSet<uint> Wcids = BuildWcids();

    private static HashSet<uint> BuildWcids()
    {
        var wcids = new HashSet<uint>();

        for (var craft = 0; craft < FirstWcids.Length; craft++)
        {
            wcids.UnionWith(GetGradeWcids(craft));
        }

        return wcids;
    }

    public static bool IsGradedCraft(uint wcid)
    {
        return Wcids.Contains(wcid);
    }

    /// <summary>
    /// Gives an older graded craft its weenie's current name and plural name
    /// </summary>
    public static void RefreshName(WorldObject item)
    {
        if (!IsGradedCraft(item.WeenieClassId))
        {
            return;
        }

        var weenie = DatabaseManager.World.GetCachedWeenie(item.WeenieClassId);

        if (weenie == null)
        {
            return;
        }

        foreach (var property in new[] { PropertyString.Name, PropertyString.PluralName })
        {
            var current = weenie.GetProperty(property);

            if (current != null && current != item.GetProperty(property))
            {
                item.SetProperty(property, current);
            }
        }
    }
}
