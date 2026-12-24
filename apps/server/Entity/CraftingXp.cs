using System;
using System.Collections.Generic;
using ACE.Database.Models.World;
using ACE.Entity.Enum;

namespace ACE.Server.Entity;

/// <summary>
/// How much crafting XP a craft is worth, as the bonusMod of Player.TryAwardCraftingXp. The mod follows what the craft
/// costs (daralet-design/crafting/crafting-xp.md): 1.0 is a craft that uses up one crafting material. A click alone is worth HandsOnly,
/// each material used up adds PartMod, and reagents bought from vendors add the same for a material's worth of pyreals.
/// </summary>
public static class CraftingXp
{
    /// <summary>
    /// A craft that uses up nothing worth farming: reshaping arrowheads, putting heads on shafts, retail kitchen steps
    /// </summary>
    public const float HandsOnly = 0.15f;

    /// <summary>
    /// Each crafting material used up, on top of the click. One material is 1.0 in all.
    /// </summary>
    public const float PartMod = 0.85f;

    /// <summary>
    /// Sawing and whittling sticks, which are bought for next to nothing and never stop paying (GetRecipeDifficulty)
    /// </summary>
    public const float ShaftMod = 0.05f;

    /// <summary>
    /// Sharpening a full stack of ammo. It uses up nothing, but the same ammo can't be sharpened again until it's fired.
    /// </summary>
    public const float SharpenMod = 0.5f;

    /// <summary>
    /// The most that bought reagents count for in one craft, in materials, so a rich crafter can't buy the skill
    /// (a Platinum Scarab costs 25 materials' worth)
    /// </summary>
    public const float MaxBoughtParts = 2.0f;

    /// <summary>
    /// The campfire and the alchemy table: the first half of a two-step craft made from one material
    /// </summary>
    public const float StationMod = HandsOnly + PartMod * 0.5f;

    public const float GemCarvingMod = 3.0f;
    public const float TrophySolventMod = 3.0f;
    public const float TrophyEssenceMod = 3.0f;

    /// <summary>
    /// Salvage gems (spellcrafting, imbues, trinkets) drop about a tenth as often as metals
    /// </summary>
    public const float GemTinkerMod = 8.0f;

    /// <summary>
    /// Materials worked twice by the same skill, so each step counts half of one: hides, leather and fur, the campfire's
    /// and alchemy table's bundles, dye plants
    /// </summary>
    private static readonly HashSet<uint> HalfParts =
    [
        // Beast Hides
        1052500, 1052679, 1052501, 1052680, 1052502, 1052681, 1052503,
        // Leather and fur
        1052553, 1052554, 1052555, 1052556, 1052557, 1052558, 1052559, 1052560,
        1052755, 1052756, 1052757, 1052758, 1052759, 1052760,
        // Monster Steaks
        1053936, 1064000, 1053940, 1064004, 1053944, 1064008, 1053948,
        // Osseus Distillates
        1053956, 1064012, 1053960, 1064016, 1053964, 1064020, 1053968,
        // Dye plants, whole and crushed
        8037, 8038, 8039, 8040, 8041, 8042, 8644, 8645, 8646, 8647, 8648, 8649,
        11472, 11473, 11474, 11553, 11554, 11555,
    ];

    /// <summary>
    /// What the reagents used up in Daralet's crafts cost at a vendor
    /// </summary>
    private static readonly Dictionary<uint, int> BoughtReagents = new()
    {
        { 5795, 20 }, // Hot Sauce
        { 4755, 20 }, // Brine
        { 5333, 20 }, // Health Oil
        { 5335, 20 }, // Stamina Oil
        { 5330, 20 }, // Acid Oil
        { 4750, 20 }, // Fire Oil
        { 5331, 20 }, // Frost Oil
        { 5332, 20 }, // Lightning Oil
        { 5338, 50 }, // Neutral Balm
        { 1052676, 10 }, // Tanner's Oil
        { 1052677, 10 }, // Linen Thread
        { 1069006, 25 }, // Smelting Pot
        { 1069005, 25 }, // Lense Frame
        { 691, 10 }, // Lead Scarab
        { 689, 50 }, // Iron Scarab
        { 686, 100 }, // Copper Scarab
        { 688, 250 }, // Silver Scarab
        { 687, 500 }, // Gold Scarab
        { 690, 1000 }, // Pyreal Scarab
        { 8897, 40000 }, // Platinum Scarab
    };

    /// <summary>
    /// Sawing and whittling Long Sticks: difficulty 1, but every tier of ammo needs them
    /// </summary>
    private static readonly HashSet<uint> ShaftRecipes = [398, 399, 2585, 10450, 10451];

    /// <summary>
    /// The mod for a recipe, from what this attempt uses up. A failure that keeps its ingredients is only worth the click.
    /// </summary>
    public static float GetRecipeMod(Recipe recipe, uint sourceWcid, uint targetWcid, bool success)
    {
        if (ShaftRecipes.Contains(recipe.Id))
        {
            return ShaftMod;
        }

        var sourceChance = success ? recipe.SuccessDestroySourceChance : recipe.FailDestroySourceChance;
        var sourceAmount = success ? recipe.SuccessDestroySourceAmount : recipe.FailDestroySourceAmount;
        var targetChance = success ? recipe.SuccessDestroyTargetChance : recipe.FailDestroyTargetChance;
        var targetAmount = success ? recipe.SuccessDestroyTargetAmount : recipe.FailDestroyTargetAmount;

        return GetRecipeMod(
            (int)recipe.Difficulty,
            sourceWcid,
            sourceChance > 0 ? (int)sourceAmount : 0,
            targetWcid,
            targetChance > 0 ? (int)targetAmount : 0
        );
    }

    /// <summary>
    /// The mod for a craft that uses up these amounts of its two ingredients. Anything that isn't a material or a bought
    /// reagent (tools, and items made in an earlier step) adds nothing: its cost was already paid for.
    /// </summary>
    public static float GetRecipeMod(int difficulty, uint sourceWcid, int sourceAmount, uint targetWcid, int targetAmount)
    {
        var parts = GetParts(sourceWcid) * sourceAmount + GetParts(targetWcid) * targetAmount;

        var pyreals =
            BoughtReagents.GetValueOrDefault(sourceWcid) * sourceAmount
            + BoughtReagents.GetValueOrDefault(targetWcid) * targetAmount;

        var boughtParts = Math.Min((float)pyreals / GetPartValue(difficulty), MaxBoughtParts);

        return HandsOnly + PartMod * (parts + boughtParts);
    }

    private static float GetParts(uint wcid)
    {
        if (HalfParts.Contains(wcid))
        {
            return 0.5f;
        }

        return BankCategories.IsAnimalPart(wcid) ? 1.0f : 0.0f;
    }

    /// <summary>
    /// What one crafting material of the craft's grade sells for: 25 at grade 1, doubling up to 1,600 at grade 7
    /// </summary>
    public static int GetPartValue(int difficulty)
    {
        var grade = Math.Clamp(difficulty / 25, 0, 6);

        return 25 << grade;
    }

    /// <summary>
    /// The difficulty a recipe's XP is judged at. Shafts are judged at the crafter's own skill, so they never stop paying.
    /// </summary>
    public static int GetRecipeDifficulty(uint recipeId, uint recipeDifficulty, uint playerSkill)
    {
        return ShaftRecipes.Contains(recipeId) ? (int)Math.Max(recipeDifficulty, playerSkill) : (int)recipeDifficulty;
    }

    /// <summary>
    /// The mod for a tinker or imbue, per armor slot, by how rarely its salvage drops
    /// </summary>
    public static float GetTinkerMod(MaterialType? material)
    {
        switch (material)
        {
            case MaterialType.Iron:
            case MaterialType.Copper:
            case MaterialType.Brass:
            case MaterialType.Silver:
            case MaterialType.Pyreal:
            case MaterialType.Steel:
            case MaterialType.Bronze:
            case MaterialType.Gold:
                return 2.0f;

            case MaterialType.Leather:
            case MaterialType.ArmoredilloHide:
            case MaterialType.GromnieHide:
            case MaterialType.ReedSharkHide:
            case MaterialType.MattekarHide:
                return 2.5f;

            case MaterialType.Ebony:
            case MaterialType.Mahogany:
            case MaterialType.Oak:
            case MaterialType.Pine:
            case MaterialType.Teak:
                return 3.0f;

            case MaterialType.Linen:
            case MaterialType.Satin:
            case MaterialType.Silk:
            case MaterialType.Velvet:
            case MaterialType.Wool:
                return 4.0f;

            default:
                return GemTinkerMod;
        }
    }

    /// <summary>
    /// Writing a scroll takes its spell level squared in Spell Dust: as many scrolls of that level as its level
    /// </summary>
    public static float GetScrollMod(uint spellLevel)
    {
        return Math.Max(1, spellLevel);
    }
}
