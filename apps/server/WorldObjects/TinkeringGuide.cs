using System.Collections.Generic;
using System.Linq;
using System.Text;
using ACE.Entity.Enum;
using MT = ACE.Entity.Enum.MaterialType;

namespace ACE.Server.WorldObjects;

/// <summary>
/// The tinkering pages at the back of each Recipe Book (see RecipeBookService): which salvage a skill applies and what
/// each one does. Which skill a salvage uses comes from Salvage.TinkeringTarget, so moving a material to another skill
/// moves it to that skill's book; the effect text below is written by hand from TinkerEffects and TrinketTinkering and has to be
/// kept in step with it. Materials with no effect there (most Jewelcrafting gems) are left out.
/// </summary>
public static class TinkeringGuide
{
    private sealed record Effect(string Name, string Text);

    private static readonly Dictionary<MT, Effect> Effects = new()
    {
        // Weaponsmithing (melee and thrown weapons): +5% Damage and a secondary, or +7.5% and slower Weapon Time for Iron
        [MT.Iron] = new("Iron", "+7.5% Damage, +2.5% Weapon Time."),
        [MT.Copper] = new("Copper", "+5% Damage, +2.5% Attack."),
        [MT.Brass] = new("Brass", "+5% Damage, +2.5% Physical Defense."),
        [MT.Silver] = new("Silver", "+5% Damage, +2.5% Magic Defense."),
        [MT.Pyreal] = new("Pyreal", "+5% Damage, -2.5% Weapon Time."),

        // Armorsmithing (Heavy), Leatherworking (Light), Weaving (Cloth): +5% Armor and Ward and a per-slot secondary
        [MT.Steel] = new("Steel", "+7.5% Armor and Ward, +0.5% stamina/mana cost penalty per slot."),
        [MT.Bronze] = new("Bronze", "+5% Armor and Ward, +0.125% Attack and Two-Handed Combat (or Shield) per slot."),
        [MT.Gold] = new("Gold", "+5% Armor and Ward, +0.125% Perception and Health Regeneration per slot."),
        [MT.Leather] = new("Leather", "+7.5% Armor and Ward, +0.5% stamina/mana cost penalty per slot."),
        [MT.ArmoredilloHide] = new("Armoredillo Hide", "+5% Armor and Ward, +0.125% Attack and Dual Wield (or Shield) per slot."),
        [MT.ReedSharkHide] = new("Reedshark Hide", "+5% Armor and Ward, +0.25% Run per slot."),
        [MT.MattekarHide] = new("Mattekar Hide", "+5% Armor and Ward, +0.125% Perception and Stamina Regeneration per slot."),
        [MT.GromnieHide] = new("Gromnie Hide", "+5% Armor and Ward, +0.125% Deception and Stamina Regeneration per slot."),
        [MT.Linen] = new("Linen", "+7.5% Armor and Ward, +0.5% stamina/mana cost penalty per slot."),
        [MT.Velvet] = new("Velvet", "+5% Armor and Ward, +0.125% War Magic and Mana Conversion per slot."),
        [MT.Silk] = new("Silk", "+5% Armor and Ward, +0.125% Life Magic and Mana Conversion per slot."),
        [MT.Wool] = new("Wool", "+5% Armor and Ward, +0.125% Perception and Mana Regeneration per slot."),
        [MT.Satin] = new("Satin", "+5% Armor and Ward, +0.125% Deception and Mana Regeneration per slot."),

        // Woodworking (missile launchers): +5% of the untinkered Damage Modifier and a secondary
        [MT.Mahogany] = new("Mahogany", "+7.5% of the untinkered Damage Modifier, +2.5% Weapon Time."),
        [MT.Pine] = new("Pine", "+5% of the untinkered Damage Modifier, +2.5% Attack."),
        [MT.Oak] = new("Oak", "+5% of the untinkered Damage Modifier, -2.5% Weapon Time."),
        [MT.Teak] = new("Teak", "+5% of the untinkered Damage Modifier, +2.5% Physical Defense."),
        [MT.Ebony] = new("Ebony", "+5% of the untinkered Damage Modifier, +2.5% Magic Defense."),

        // Spellcrafting (casters): +5% of the untinkered Elemental Damage and Restoration Modifiers and a secondary
        [MT.GreenGarnet] = new("Green Garnet", "+5% of the untinkered Elemental Damage and Restoration Modifiers, +2.5% War Magic."),
        [MT.LavenderJade] = new("Lavender Jade", "+5% of the untinkered Elemental Damage and Restoration Modifiers, +2.5% Life Magic."),
        [MT.Malachite] = new("Malachite", "+5% of the untinkered Elemental Damage and Restoration Modifiers, +2.5% Physical Defense."),
        [MT.Amethyst] = new("Amethyst", "+5% of the untinkered Elemental Damage and Restoration Modifiers, +2.5% Magic Defense."),
        [MT.Opal] = new("Opal", "+5% of the untinkered Elemental Damage and Restoration Modifiers, +2.5% Mana Conversion."),

        // Jewelcrafting
        [MT.Moonstone] = new("Moonstone", "+2% Ward, +0.125% Mana Conversion."),
        [MT.WhiteJade] = new("White Jade", "+3% Ward."),
        [MT.Carnelian] = new("Carnelian", "+2% Ward, +0.125% Attack."),
        [MT.LapisLazuli] = new("Lapis Lazuli", "+2% Ward, +0.125% War Magic and Life Magic."),
        [MT.Onyx] = new("Onyx", "+2% Ward, +0.125% Physical Defense and Magic Defense."),
        [MT.Citrine] = new("Citrine", "+2% Ward, +0.125% Health, Stamina and Mana Regeneration."),

        // Gearcrafting (Sigil Trinkets only, TrinketTinkering)
        [MT.Hematite] = new("Hematite", "-4% Cooldown, down to half of the best a trinket can drop with."),
        [MT.TigerEye] = new("Tiger Eye", "+5% Trigger Chance, up to 100%."),
        [MT.Bloodstone] = new("Bloodstone", "-10% of the Vitals it Reserves."),
        [MT.Sapphire] = new("Sapphire", "Imbue - Echo: a 25% chance that a trigger doesn't start the cooldown."),
        [MT.Ruby] = new("Ruby", "Imbue - Siphon: each trigger gives back the vitals the trinket reserves (half on a Fast trinket, double on a Long one)."),
        [MT.Amber] = new("Amber", "Imbue - Lingering: the spells the trinket casts last 50% longer."),
        [MT.Diamond] = new("Diamond", "Imbue - Desperation: double Trigger Chance while your health is under 50%."),
    };

    private sealed record Imbue(MT Material, string Name, string WeaponEffect, string ArmorEffect);

    /// <summary>
    /// Salvage.ImbueSalvage and the effects HandleTinkering gives them. Gems with no armor effect only go on weapons.
    /// </summary>
    private static readonly List<Imbue> Imbues = new()
    {
        new(MT.Aquamarine, "Aquamarine", "Cold Rending", null),
        new(MT.BlackGarnet, "Black Garnet", "Pierce Rending", null),
        new(MT.Emerald, "Emerald", "Acid Rending", null),
        new(MT.ImperialTopaz, "Imperial Topaz", "Slash Rending", null),
        new(MT.Jet, "Jet", "Lightning Rending", null),
        new(MT.RedGarnet, "Red Garnet", "Fire Rending", null),
        new(MT.WhiteSapphire, "White Sapphire", "Bludgeon Rending", null),
        new(MT.BlackOpal, "Black Opal", "Critical Strike", "Critical Resistance"),
        new(MT.FireOpal, "Fire Opal", "Crippling Blow", "Critical Damage Resistance"),
        new(MT.Sunstone, "Sunstone", "Armor Rending", "Armor Tempering"),
        new(MT.Tourmaline, "Tourmaline", "Ward Rending", "Ward Tempering"),
    };

    /// <summary>
    /// What each skill imbues, following Salvage.GetOffensiveImbuingSkill (the imbue gem uses the skill of the item
    /// it's applied to, not its own).
    /// </summary>
    private static readonly Dictionary<Skill, (string Items, bool Weapons, bool Armor)> ImbueTargets = new()
    {
        [Skill.Weaponsmithing] = ("melee and thrown weapons", true, false),
        [Skill.Armorsmithing] = ("heavy armor", false, true),
        [Skill.Woodworking] = ("bows, crossbows and atlatls", true, false),
        [Skill.Spellcrafting] = ("wands, orbs and staves", true, false),
        [Skill.Leatherworking] = ("light armor", false, true),
        [Skill.Weaving] = ("cloth armor", false, true),
        [Skill.Jewelcrafting] = ("jewelry", false, false),
    };

    private const string Introduction =
        "Tinkering\n\nApply salvage to an item to improve it. Your chance depends on your skill, the workmanship of the "
        + "salvage and the item, and how often the item has been tinkered already. An item can be tinkered as many times as its workmanship. \"Per slot\" bonuses grow with the "
        + "number of body parts the armor covers.";

    /// <summary>
    /// The tinkering blocks for a skill's book, or none when the skill doesn't tinker.
    /// </summary>
    /// <summary>
    /// Brass and Silver on Heavy armor (Armorsmithing); TinkeringTarget lists them under Weaponsmithing
    /// </summary>
    private static readonly Dictionary<MT, Effect> SharedArmorEffects = new()
    {
        [MT.Brass] = new("Brass", "+5% Armor and Ward, +0.125% Physical Defense and Magic Defense per slot."),
        [MT.Silver] = new("Silver", "+5% Armor and Ward, +0.125% Deception and Health Regeneration per slot."),
    };

    public static List<string> GetBlocks(Skill skill)
    {
        var blocks = new List<string>();

        var materials = Salvage
            .TinkeringTarget.Where(t => t.Value == skill && t.Key.HasValue && Effects.ContainsKey(t.Key.Value))
            .Select(t => Effects[t.Key.Value])
            .ToList();

        if (skill == Skill.Armorsmithing)
        {
            materials.AddRange(SharedArmorEffects.Values);
        }

        ImbueTargets.TryGetValue(skill, out var imbueTargets);
        var hasImbues = imbueTargets.Items != null;

        if (materials.Count == 0 && !hasImbues)
        {
            return blocks;
        }

        blocks.Add(Introduction);

        foreach (var effect in materials)
        {
            blocks.Add($"{effect.Name}\n{effect.Text}");
        }

        if (hasImbues)
        {
            blocks.Add(GetImbueBlock(imbueTargets.Items, imbueTargets.Weapons, imbueTargets.Armor));
        }

        return blocks;
    }

    private static string GetImbueBlock(string items, bool weapons, bool armor)
    {
        var sb = new StringBuilder();
        sb.Append($"Imbues\nThis skill imbues {items}. An item can be imbued once it has been fully tinkered.");

        foreach (var imbue in Imbues)
        {
            if (weapons && armor)
            {
                sb.Append(
                    imbue.ArmorEffect == null
                        ? $"\n{imbue.Name}: {imbue.WeaponEffect} (weapons only)"
                        : $"\n{imbue.Name}: {imbue.WeaponEffect}, or {imbue.ArmorEffect} on armor"
                );
            }
            else if (armor)
            {
                if (imbue.ArmorEffect != null)
                {
                    sb.Append($"\n{imbue.Name}: {imbue.ArmorEffect}");
                }
            }
            else if (items == "jewelry")
            {
                // Jewelry takes only the gems that aren't weapon-only, with effects of its own
                if (JewelryImbues.ImbueGems.TryGetValue(imbue.Material, out var jewelryImbue))
                {
                    sb.Append($"\n{imbue.Name}: {JewelryImbues.GetName(jewelryImbue)}. {JewelryImbues.GetDescription(jewelryImbue)}");
                }
            }
            else
            {
                sb.Append($"\n{imbue.Name}: {imbue.WeaponEffect}");
            }
        }

        return sb.ToString();
    }
}
