using System;
using System.Collections.Generic;

namespace ACE.Server.Factories.Tables;

/// <summary>
/// Names a trophy after the creature that dropped it: a Lich's Skull is a Lich Skull
/// </summary>
public static class TrophyCreatureNames
{
    /// <summary>
    /// What follows the creature's name, for each trophy that many kinds of creature share. The kind of creature is left
    /// out, as its name nearly always has it already. Retail trophies with a name of their own aren't here.
    /// </summary>
    private static readonly Dictionary<string, string> PartNames = new()
    {
        { "Armoredillo Hide", "Hide" },
        { "Armoredillo Spine", "Spine" },
        { "Auroch Meat", "Meat" },
        { "Auroch Horn", "Horn" },
        { "Banderling Scalp", "Scalp" },
        { "Banderling Blood", "Blood" },
        { "Chittick Spine", "Spine" },
        { "Chittick Head", "Head" },
        { "Drudge Guts", "Guts" },
        { "Drudge Charm", "Charm" },
        { "Ectoplasm", "Ectoplasm" },
        { "Doll Mask", "Mask" },
        { "Violet Energy", "Violet Energy" },
        { "Grievver Silk", "Silk" },
        { "Grievver Tibia", "Tibia" },
        { "Gromnie Tooth", "Tooth" },
        { "Gromnie Wing", "Wing" },
        { "Brown Lump", "Brown Lump" },
        { "K'nath Egg", "Egg" },
        { "Lugian Blood", "Blood" },
        { "Lugian Sinew", "Sinew" },
        { "Mattekar Hide", "Hide" },
        { "Mattekar Horn", "Horn" },
        { "Mite Fur", "Fur" },
        { "Mite Heart", "Heart" },
        { "Monougat", "Monougat" },
        { "Monouga Skull", "Skull" },
        { "Mosswart Eggs", "Eggs" },
        { "Swamp Stone", "Swamp Stone" },
        { "Mu-miyah Arm", "Arm" },
        { "Tomb Dust", "Tomb Dust" },
        { "Niffis Shell", "Shell" },
        { "Niffis Pearl", "Pearl" },
        { "Olthoi Claw", "Claw" },
        { "Olthoi Ichor", "Ichor" },
        { "Wasp Venom", "Venom" },
        { "Wasp Wing", "Wing" },
        { "Rat Tail", "Tail" },
        { "Rat Saliva", "Saliva" },
        { "Reedshark Fang", "Fang" },
        { "Reedshark Hide", "Hide" },
        { "Sclavus Hide", "Hide" },
        { "Sclavus Tongue", "Tongue" },
        { "Shreth Tooth", "Tooth" },
        { "Shreth Hide", "Hide" },
        { "Old Bone", "Bone" },
        { "Skull", "Skull" },
        { "Tusker Pelt", "Pelt" },
        { "Tusker Tusk", "Tusk" },
        { "Undead Leg", "Leg" },
        { "Mnemosyne", "Mnemosyne" },
        { "Ursuin Fang", "Fang" },
        { "Ursuin Hide", "Hide" },
        { "Zefir Gossamer", "Gossamer" },
        { "Zefir Wing", "Wing" },
        { "Wisp Heart", "Heart" },
        { "Wisp Essence", "Essence" },
        { "Tumerok Insignia", "Insignia" },
        { "Tumerok Salted Meats", "Salted Meats" },
        { "Moarsmuck", "Muck" },
        { "Moarsman Head", "Head" },
        { "Crystalized Fire", "Crystal" },
        { "Crystalized Frost", "Crystal" },
        { "Crystalized Acid", "Crystal" },
        { "Crystalized Lightning", "Crystal" },
        { "Copper Heart", "Heart" },
        { "Granite Heart", "Heart" },
        { "Iron Heart", "Heart" },
        { "Wood Heart", "Heart" },
        { "Obsidian Heart", "Heart" },
        { "Mud Golem Heart", "Heart" },
        { "Sand Golem Heart", "Heart" },
        { "Water Golem Heart", "Heart" },
        { "Glacial Golem Heart", "Heart" },
    };

    /// <summary>
    /// True if this trophy (by its plain name, such as Armoredillo Spine) is named after its creature
    /// </summary>
    public static bool IsNamedAfterCreature(string trophyName)
    {
        return trophyName != null && PartNames.ContainsKey(trophyName);
    }

    /// <summary>
    /// Returns the plain name if the trophy isn't named after its creature, or the creature isn't known
    /// </summary>
    public static string Get(string trophyName, string creatureName)
    {
        if (string.IsNullOrWhiteSpace(creatureName) || !IsNamedAfterCreature(trophyName))
        {
            return trophyName;
        }

        var partName = PartNames[trophyName];
        var name = creatureName.Trim();

        // Bleached Bones drop a Bleached Bone
        if (name.EndsWith(" " + partName + "s", StringComparison.Ordinal))
        {
            return name[..^1];
        }

        return $"{name} {partName}";
    }
}
