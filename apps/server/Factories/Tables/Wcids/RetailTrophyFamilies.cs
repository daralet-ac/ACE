using System.Collections.Generic;
using System.Linq;
using ACE.Entity.Enum;

namespace ACE.Server.Factories.Tables.Wcids;

/// <summary>
/// A retail trophy brought back with quality levels (daralet-design/trophies/retail-trophy-families.md, daralet-design/trophies/golem-heart-trophies.md).
/// </summary>
/// <param name="BaseWcid">The WCID quality 1 has, or would have. Ten numbers are reserved per family.</param>
/// <param name="RetailWcid">The original single-quality item, which recipes are written against.</param>
/// <param name="Generic">The generic trophy whose essence it makes. Null for golem hearts, which have none.</param>
/// <param name="MinQuality">The lowest quality with an item.</param>
/// <param name="MaxQuality">The highest quality with an item.</param>
/// <param name="Name">The name without its quality word.</param>
public sealed record RetailTrophyFamily(
    uint BaseWcid,
    uint RetailWcid,
    WeenieClassName? Generic,
    int MinQuality,
    int MaxQuality,
    string Name
);

/// <summary>
/// The retail trophies with their own quality family. Only the qualities the family's creatures can roll have
/// an item, so widen a family's range here when its new qualities are added to world-db.
/// </summary>
public static class RetailTrophyFamilies
{
    public static readonly IReadOnlyList<RetailTrophyFamily> All =
    [
        // Golem hearts
        new(1055750, 3670, null, 1, 4, "Copper Heart"),
        new(1055760, 3671, null, 1, 5, "Granite Heart"),
        new(1055770, 3672, null, 1, 4, "Iron Heart"),
        new(1055780, 3673, null, 1, 5, "Wood Heart"),
        new(1055790, 9324, null, 1, 7, "Obsidian Heart"),
        new(1055800, 11351, null, 1, 5, "Mud Golem Heart"),
        new(1055810, 11352, null, 1, 4, "Sand Golem Heart"),
        new(1055820, 11354, null, 1, 5, "Water Golem Heart"),
        new(1055830, 23201, null, 1, 7, "Glacial Golem Heart"),

        // Retail trophies
        new(1070000, 4232, WeenieClassName.W_ARMOREDILLOHIDETROPHY_CLASS, 1, 1, "Small Armoredillo Hide"),
        new(1070010, 4234, WeenieClassName.W_ARMOREDILLOHIDETROPHY_CLASS, 1, 5, "Large Armoredillo Hide"),
        new(1070020, 8471, WeenieClassName.W_ARMOREDILLOHIDETROPHY_CLASS, 2, 4, "Sturdy Armoredillo Hide"),
        new(1070030, 3689, WeenieClassName.W_ARMOREDILLOSPINE_CLASS, 1, 1, "Grey Spine"),
        new(1070040, 3691, WeenieClassName.W_ARMOREDILLOSPINE_CLASS, 1, 2, "Shore Armoredillo Spine"),
        new(1070050, 3690, WeenieClassName.W_ARMOREDILLOSPINE_CLASS, 1, 2, "Sandy Armoredillo Spine"),
        new(1070060, 3688, WeenieClassName.W_ARMOREDILLOSPINE_CLASS, 1, 2, "Bronze Armoredillo Spine"),
        new(1070070, 8424, WeenieClassName.W_ARMOREDILLOSPINE_CLASS, 2, 4, "Island Armoredillo Spine"),
        new(1070080, 22950, WeenieClassName.W_ARMOREDILLOSPINE_CLASS, 3, 5, "Hoary Armoredillo Spine"),
        new(1070090, 7039, WeenieClassName.W_AUROCHHORNTROPHY_CLASS, 1, 4, "Fire Auroch Horn"),
        new(1070100, 7040, WeenieClassName.W_DRUDGEGUTS_CLASS, 2, 7, "Ravener Guts"),
        new(1070110, 28205, WeenieClassName.W_GROMNIETOOTH_CLASS, 1, 2, "Azure Gromnie Tooth"),
        new(1070120, 3676, WeenieClassName.W_GROMNIETOOTH_CLASS, 1, 2, "Jade Gromnie Tooth"),
        new(1070130, 28209, WeenieClassName.W_GROMNIETOOTH_CLASS, 1, 2, "Rust Gromnie Tooth"),
        new(1070140, 3677, WeenieClassName.W_GROMNIETOOTH_CLASS, 1, 2, "Swamp Gromnie Tooth"),
        new(1070150, 3675, WeenieClassName.W_GROMNIETOOTH_CLASS, 1, 2, "Ivory Gromnie Tooth"),
        new(1070160, 3674, WeenieClassName.W_GROMNIETOOTH_CLASS, 1, 3, "Ash Gromnie Tooth"),
        new(1070170, 28208, WeenieClassName.W_GROMNIETOOTH_CLASS, 2, 4, "Ebon Gromnie Tooth"),
        new(1070180, 28210, WeenieClassName.W_GROMNIETOOTH_CLASS, 3, 5, "Sable Gromnie Tooth"),
        new(1070190, 4235, WeenieClassName.W_GROMNIEWINGTROPHY_CLASS, 1, 2, "Thin Gromnie Hide"),
        new(1070200, 28202, WeenieClassName.W_GROMNIEWINGTROPHY_CLASS, 1, 2, "Durable Gromnie Hide"),
        new(1070210, 28203, WeenieClassName.W_GROMNIEWINGTROPHY_CLASS, 1, 2, "Ruddy Gromnie Hide"),
        new(1070220, 4237, WeenieClassName.W_GROMNIEWINGTROPHY_CLASS, 1, 5, "Thick Gromnie Hide"),
        new(1070230, 4236, WeenieClassName.W_GROMNIEWINGTROPHY_CLASS, 1, 2, "Ivory Gromnie Hide"),
        new(1070240, 28201, WeenieClassName.W_GROMNIEWINGTROPHY_CLASS, 2, 4, "Hardy Gromnie Hide"),
        new(1070250, 28204, WeenieClassName.W_GROMNIEWINGTROPHY_CLASS, 3, 5, "Sturdy Gromnie Hide"),
        new(1070260, 7042, WeenieClassName.W_LUGIANSINEW_CLASS, 1, 5, "Small Lugian Sinew"),
        new(1070270, 7043, WeenieClassName.W_LUGIANSINEW_CLASS, 1, 7, "Large Lugian Sinew"),
        new(1070280, 4240, WeenieClassName.W_MATTEKARHIDETROPHY_CLASS, 1, 2, "Small Mattekar Hide"),
        new(1070290, 9412, WeenieClassName.W_MATTEKARHIDETROPHY_CLASS, 3, 5, "Dire Mattekar Paw"),
        new(1070300, 9413, WeenieClassName.W_MATTEKARHIDETROPHY_CLASS, 3, 5, "Dread Mattekar Paw"),
        new(1070310, 5892, WeenieClassName.W_MATTEKARHIDETROPHY_CLASS, 4, 7, "Hoary Mattekar Hide"),
        new(1070320, 7044, WeenieClassName.W_MATTEKARHORN_CLASS, 1, 2, "Great Mattekar Horn"),
        new(1070330, 9314, WeenieClassName.W_MNEMOSYNETRPHY_CLASS, 1, 4, "Tiny Mnemosyne"),
        new(1070340, 9312, WeenieClassName.W_MNEMOSYNETRPHY_CLASS, 1, 4, "Small Mnemosyne"),
        new(1070350, 9310, WeenieClassName.W_MNEMOSYNETRPHY_CLASS, 1, 7, "Large Mnemosyne"),
        new(1070360, 10704, WeenieClassName.W_NIFFISSHELL_CLASS, 1, 2, "Small Niffis Shell"),
        new(1070370, 25903, WeenieClassName.W_NIFFISSHELL_CLASS, 1, 4, "Nefane Shell"),
        new(1070380, 4134, WeenieClassName.W_RATTAIL_CLASS, 1, 1, "Russet Rat Tail"),
        new(1070390, 3685, WeenieClassName.W_RATTAIL_CLASS, 1, 1, "White Rat Tail"),
        new(1070400, 3683, WeenieClassName.W_RATTAIL_CLASS, 1, 1, "Grey Rat Tail"),
        new(1070410, 3684, WeenieClassName.W_RATTAIL_CLASS, 1, 1, "Red Rat Tail"),
        new(1070420, 3682, WeenieClassName.W_RATTAIL_CLASS, 1, 3, "Brown Rat Tail"),
        new(1070430, 3681, WeenieClassName.W_RATTAIL_CLASS, 1, 3, "Black Rat Tail"),
        new(1070440, 4238, WeenieClassName.W_REEDSHARKHIDETROPHY_CLASS, 1, 1, "Small Reedshark Hide"),
        new(1070450, 9260, WeenieClassName.W_SCLAVUSHIDETROPHY_CLASS, 1, 3, "Small Sclavus Hide"),
        new(1070460, 8658, WeenieClassName.W_SHRETHHIDETROPHY_CLASS, 1, 2, "Small Shreth Hide"),
        new(1070470, 8657, WeenieClassName.W_SHRETHHIDETROPHY_CLASS, 1, 3, "Large Shreth Hide"),
        new(1070480, 3687, WeenieClassName.W_SKULLTROPHY_CLASS, 1, 5, "Skeleton's Skull"),
        new(1070490, 3695, WeenieClassName.W_TUMEROKINSIGNIATROPHY_CLASS, 2, 4, "Gold Tumerok Insignia"),
        new(1070500, 19477, WeenieClassName.W_UNDEADLEG_CLASS, 1, 4, "Undead Femur Bone"),
        new(1070510, 7041, WeenieClassName.W_UNDEADLEG_CLASS, 1, 5, "Undead Thighbone"),
        new(1070520, 7045, WeenieClassName.W_UNDEADLEG_CLASS, 4, 7, "Dark Revenant Thighbone"),
        new(1070530, 8674, WeenieClassName.W_URSUINHIDE_CLASS, 1, 3, "Small Ursuin Hide"),
        new(1070540, 8664, WeenieClassName.W_URSUINHIDE_CLASS, 1, 4, "Large Ursuin Hide"),
        new(1070550, 8665, WeenieClassName.W_URSUINHIDE_CLASS, 3, 5, "Ursuin Scalp"),
        new(1070560, 3703, WeenieClassName.W_WASPWINGTRPHY_CLASS, 1, 3, "Red Phyntos Wasp Wing"),
        new(1070570, 3701, WeenieClassName.W_WASPWINGTRPHY_CLASS, 1, 1, "Green Phyntos Wasp Wing"),
        new(1070580, 3699, WeenieClassName.W_WASPWINGTRPHY_CLASS, 1, 3, "Blue Phyntos Wasp Wing"),
        new(1070590, 3702, WeenieClassName.W_WASPWINGTRPHY_CLASS, 1, 3, "Mire Phyntos Wasp Wing"),
        new(1070600, 3700, WeenieClassName.W_WASPWINGTRPHY_CLASS, 1, 3, "Gold Phyntos Wasp Wing"),
        new(1070610, 7603, WeenieClassName.W_WASPWINGTRPHY_CLASS, 3, 5, "White Phyntos Wasp Wing"),
        new(1070620, 8668, WeenieClassName.W_WISPHEARTTROPHY_CLASS, 1, 7, "Sickly Wisp Heart"),
        new(1070630, 8666, WeenieClassName.W_WISPHEARTTROPHY_CLASS, 1, 7, "Pulsating Wisp Heart"),
    ];

    /// <summary>
    /// Generic trophies that share a retail trophy's name, and take over its recipes.
    /// </summary>
    private static readonly Dictionary<uint, uint> GenericRetailWcids = new()
    {
        { (uint)WeenieClassName.W_ARMOREDILLOHIDETROPHY_CLASS, 4233 }, // Armoredillo Hide
        { (uint)WeenieClassName.W_AUROCHHORNTROPHY_CLASS, 266 }, // Auroch Horn
        { (uint)WeenieClassName.W_BANDERLINGSCALPTROPHY_CLASS, 3693 }, // Banderling Scalp
        { (uint)WeenieClassName.W_DRUDGECHARMTROPHY_CLASS, 3669 }, // Drudge Charm
        { (uint)WeenieClassName.W_GRIEVVERTIBIA_CLASS, 19476 }, // Grievver Tibia
        { (uint)WeenieClassName.W_MATTEKARHIDETROPHY_CLASS, 4241 }, // Mattekar Hide
        { (uint)WeenieClassName.W_NIFFISPEARL_CLASS, 10705 }, // Niffis Pearl
        { (uint)WeenieClassName.W_NIFFISSHELL_CLASS, 10703 }, // Niffis Shell
        { (uint)WeenieClassName.W_OLTHOICLAWTROPHY_CLASS, 3679 }, // Olthoi Claw
        { (uint)WeenieClassName.W_OLTHOIICHOR_CLASS, 10864 }, // Olthoi Ichor
        { (uint)WeenieClassName.W_REEDSHARKHIDETROPHY_CLASS, 4239 }, // Reedshark Hide
        { (uint)WeenieClassName.W_SCLAVUSHIDETROPHY_CLASS, 9258 }, // Sclavus Hide
        { (uint)WeenieClassName.W_SCLAVUSTONGUE_CLASS, 7046 }, // Sclavus Tongue
        { (uint)WeenieClassName.W_SHRETHHIDETROPHY_CLASS, 8656 }, // Shreth Hide
        { (uint)WeenieClassName.W_SWAMPSTONE_CLASS, 3694 }, // Swamp Stone
        { (uint)WeenieClassName.W_URSUINFANGTROPHY_CLASS, 9261 }, // Ursuin Fang
    };

    private static readonly Dictionary<uint, RetailTrophyFamily> ByBaseWcid = All.ToDictionary(family => family.BaseWcid);

    /// <summary>
    /// The family with this base WCID, or null if it's a generic trophy or no trophy at all.
    /// </summary>
    public static RetailTrophyFamily Get(uint baseWcid)
    {
        return ByBaseWcid.GetValueOrDefault(baseWcid);
    }

    /// <summary>
    /// The retail item that the trophy with this base WCID stands in for, or 0 if there is none.
    /// </summary>
    public static uint GetRetailWcid(uint baseWcid)
    {
        return Get(baseWcid)?.RetailWcid ?? GenericRetailWcids.GetValueOrDefault(baseWcid);
    }
}
