using System.Collections.Generic;
using ACE.Database;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;

namespace ACE.Server.WorldObjects;

/// <summary>
/// The tradeable crafts come in four grades that cap the wield requirement of the item they go on. The grades were
/// renamed from Poor, plain, Quality and Exquisite to plain, Superior, Exquisite and Masterwork, the same words as the
/// found recipe quality bands, so an item made before the rename takes its weenie's current name when it loads.
/// </summary>
public static class CraftGrades
{
    /// <summary>
    /// The first WCID of each craft's four grades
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

    private static readonly HashSet<uint> Wcids = BuildWcids();

    private static HashSet<uint> BuildWcids()
    {
        var wcids = new HashSet<uint>();

        foreach (var first in FirstWcids)
        {
            for (var grade = 0u; grade < 4; grade++)
            {
                wcids.Add(first + grade);
            }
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
