using System.Collections.Generic;
using ACE.Server.Factories.Tables;

namespace ACE.Server.Entity;

/// <summary>
/// What a Reagent Pack holds: the crafting materials creatures drop, and the reagents the trade skills consume.
/// Spell components (the Component Pouch) and finished food and potions are not reagents.
/// </summary>
public static class CraftingReagents
{
    private static readonly HashSet<uint> Reagents =
    [
        // Alchemy minerals and their peas, and Chorizite
        753, 754, 755, 756, 757, 758, 759, 760, 761, 762, 763, 764,
        8302, 8305, 8306, 8307, 8308, 8309, 8310, 8311, 8313,
        7581,

        // Alchemy bases, infusions and oils (Aqua Incanta, element and Bloodseeker oils, Neutral Balm, the concentrated ones)
        4748, 4749, 4750, 5322, 5323, 5324, 5329, 5330, 5331, 5332, 5337, 5338,
        9340, 9341, 9342, 9343, 9344, 9345, 9346, 9347, 9348, 9351, 9352,

        // Dye plants, whole and crushed
        8037, 8038, 8039, 8040, 8041, 8042, 8644, 8645, 8646, 8647, 8648, 8649,
        11472, 11473, 11474, 11553, 11554, 11555,

        // Leather and fur
        1052553, 1052554, 1052555, 1052556, 1052557, 1052558, 1052559, 1052560,
        1052755, 1052756, 1052757, 1052758, 1052759, 1052760,

        // Tanner's Oil, Linen Thread
        1052676, 1052677,

        // Gearcrafting: Smelting Pot, Lense Frame
        1069006, 1069005,
    ];

    /// <summary>
    /// True for a crafting material, a reagent, or a fletching part (sticks, shafts, arrowheads).
    /// </summary>
    public static bool IsReagent(uint weenieClassId)
    {
        return BankCategories.IsAnimalPart(weenieClassId)
            || Reagents.Contains(weenieClassId)
            || VendorBaseItems.IsCraftedOnly(weenieClassId);
    }
}
