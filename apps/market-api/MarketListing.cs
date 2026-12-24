#nullable enable
using System;
using System.Collections.Generic;

namespace ACE.MarketApi;

public class MarketListing
{
    public int Id { get; set; }
    public uint ItemWeenieClassId { get; set; }
    public int ListedPrice { get; set; }
    /// <summary>0-7, or null for an item with no tier</summary>
    public int? ItemTier { get; set; }

    /// <summary>0-7, or -1 for the vendor that takes items of any tier</summary>
    public int MarketVendorTier { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public string? ItemName { get; set; }
    public string? ItemDesc { get; set; }
    public string? IconHex { get; set; }
    // Salvage bags (and a handful of other stacked-icon items) carry a genuine PropertiesDID.
    // IconOverlay distinct from Icon — e.g. a material-specific gem/ore glyph drawn on top of the
    // generic bag art. Most items don't have one (null).
    public string? IconOverlayHex { get; set; }
    public string? IconEffect { get; set; }
    public string? IconUnderlay { get; set; }

    // Wield requirements, derived from the item's (up to 4) WieldRequirements/WieldSkillType/
    // WieldDifficulty slots. LevelReq is the first slot found with a Level requirement; ReqAttribute
    // is the first slot found requiring a primary attribute (Strength/Endurance/etc). Any remaining
    // attribute or skill requirements (beyond those two) are listed in OtherWieldRequirements as
    // pre-formatted strings (e.g. "150 War Magic").
    public int? LevelReq { get; set; }
    public string? ReqAttribute { get; set; }
    public int? ReqAttributeAmount { get; set; }
    public List<string> OtherWieldRequirements { get; set; } = new();

    // Category classification, computed server-side from the item snapshot.
    public string? ItemCategory { get; set; }
    public string? WeaponClass { get; set; }
    // The weapon's own type (Sword, Atlatl, Orb...), which decides its special property. Only the game server sets it
    // (PlayerUiWeaponType, for @playerui's descriptions): it needs the loot tables, which the Market API doesn't have.
    public string? WeaponType { get; set; }
    public string? ArmorWeightClass { get; set; }
    public string? SigilTrinketType { get; set; }
    // Recovered from the " of <Effect>" suffix the loot factory bakes into ItemName — see
    // MarketRepository.ReadListing's SigilTrinket branch.
    public string? SigilEffectName { get; set; }
    public string? JewelrySlot { get; set; }
    // "Food" | "Potion" | "HealingKit" — see MarketRepository.ReadListing's Consumable branch.
    public string? ConsumableType { get; set; }
    // "Scroll" | "Gem" | "Trophy" | "Other" — the catch-all bucket for anything not otherwise classified.
    public string? MiscType { get; set; }
    // Trophy-specific — the base species/material name recovered from the "<Quality> <Type>" name
    // (e.g. "Damaged Armoredillo Hide" -> "Armoredillo Hide"), and the 1-10 TrophyQuality roll.
    public string? TrophyType { get; set; }
    public int? TrophyQuality { get; set; }
    // Gem-specific — covers both loose gemstones (WeenieType.Gem, MaterialType + ItemWorkmanship)
    // and carved jewels (WeenieType.Jewel, JewelMaterialType + JewelQuality) under one pair of
    // fields, since they're the same "gem" concept to a buyer, just at different craft stages.
    public string? GemMaterialType { get; set; }
    public int? GemQuality { get; set; }
    public bool? IsCarvedJewel { get; set; }
    // Scroll-specific — the magic school of the spell it casts, resolved from a client-DAT-derived
    // static lookup (no school column exists in ace_world.spell) — see SpellSchools.json.
    public string? SpellSchool { get; set; }
    public List<string> Coverage { get; set; } = new();
    public List<string> ImbuedEffects { get; set; } = new();

    // Named mods/bonuses (Gear* ratings, imbue effects, Cleaving/Crushing/Biting/Primacy) — the
    // client's "Properties"/"Additional Properties" tooltip list, derived from the item's own
    // properties. See MarketRepository.ComputeMods for sourcing.
    public List<string> Properties { get; set; } = new();

    // The amounts of the Properties that roll (Biting Strike, Crushing Blow, Stamina Cost Reduction, Armor and Ward
    // Cleaving), by the same names, as whole percents worked out the way appraisal does. Null when none of them is on it.
    public Dictionary<string, double>? PropertyValues { get; set; }

    // Spell names on the item (PropertiesSpellBook, resolved against ace_world.spell).
    public List<string> Spells { get; set; } = new();

    public int? Sockets { get; set; }

    // What's in each jewel socket, in order, as appraisal lists them (AppraiseInfo.SetJewelcraftingUseText): the jewel's
    // material and quality, "Black Garnet (5)", or "" for an empty socket. Null when the item has no sockets.
    public List<string>? SocketJewels { get; set; }

    // Weapon stats (melee/missile/caster — only the relevant subset is populated).
    public int? BaseDamage { get; set; }
    public double? DamageVariance { get; set; }
    public double? AvgDamage { get; set; }
    // The damage the weapon deals, from its DamageType flags: "Slashing", or "Slashing/Piercing" for more than one.
    public string? DamageType { get; set; }
    // Anim speed multiplier (1.0-2.5, higher = faster) — clamp(2.0 - WeaponTime/100, 1.0, 2.5).
    // Null for casters (no WeaponTime property).
    public double? Speed { get; set; }
    // The item's own WeaponTime property (lower is faster), as appraisal shows it. Null for casters.
    public int? WeaponTime { get; set; }
    // Attacks (or, for casters, bolts cast) a second at 0 Quickness: 1 / the cycle time Dps uses.
    public double? AttacksPerSecond { get; set; }
    public double? DamageMod { get; set; }
    public double? ElementalDamageMod { get; set; }
    public double? RestorationMod { get; set; }
    public int? ElementalDamageBonus { get; set; }
    public double? WeaponOffense { get; set; }
    public double? WeaponWarMagicMod { get; set; }
    public double? WeaponLifeMagicMod { get; set; }
    public double? WeaponPhysicalDefense { get; set; }
    public double? WeaponMagicalDefense { get; set; }
    public double? Dps { get; set; }
    public int? Spellcraft { get; set; }
    public int? Difficulty { get; set; }
    public int? Mana { get; set; }
    // The item's ManaRate: mana it uses a second while its spells are on, as a negative number (-0.0333 is one point
    // every 30 seconds). Null when it has none.
    public double? ManaRate { get; set; }
    // The chance a hit casts the weapon's proc spell (its ProcSpellRate, 0.125 for 12.5%), only when it has one.
    public double? ProcChance { get; set; }
    public int? Workmanship { get; set; }
    public int? NumTimesTinkered { get; set; }

    // Armor stats.
    public int? ArmorSlots { get; set; }
    public int? ArmorLevel { get; set; }
    public int? WardLevel { get; set; }
    public double? WardPerSlot { get; set; }
    public double? ArmorModVsSlash { get; set; }
    public double? ArmorModVsPierce { get; set; }
    public double? ArmorModVsBludgeon { get; set; }
    public double? ArmorModVsCold { get; set; }
    public double? ArmorModVsFire { get; set; }
    public double? ArmorModVsAcid { get; set; }
    public double? ArmorModVsElectric { get; set; }
    public double? ArmorModVsNether { get; set; }

    // Weight-class-specific armor mods — which of these an item can actually roll depends on its
    // ArmorWeightClass (see LootGenerationFactory_Clothing.cs's Cloth/Light/Heavy branches):
    // Cloth: WarMagic/LifeMagic/ManaRegen/ManaConversion (+ shared Perception/Deception below).
    // Light: Attack/Shield/DualWield/Thievery/Run/StaminaRegen (+ shared Perception/Deception).
    // Heavy: Attack/PhysicalDef/MagicDef/Shield/TwohandedCombat/HealthRegen (+ shared Perception/Deception).
    public double? ArmorWarMagicMod { get; set; }
    public double? ArmorLifeMagicMod { get; set; }
    public double? ArmorManaRegenMod { get; set; }
    public double? ArmorManaConversionMod { get; set; }
    public double? ArmorAttackMod { get; set; }
    public double? ArmorShieldMod { get; set; }
    public double? ArmorDualWieldMod { get; set; }
    public double? ArmorThieveryMod { get; set; }
    public double? ArmorRunMod { get; set; }
    public double? ArmorStaminaRegenMod { get; set; }
    public double? ArmorPhysicalDefMod { get; set; }
    public double? ArmorMagicDefMod { get; set; }
    public double? ArmorTwohandedCombatMod { get; set; }
    public double? ArmorHealthRegenMod { get; set; }
    public double? ArmorPerceptionMod { get; set; }
    public double? ArmorDeceptionMod { get; set; }

    // Clothing's vital mods (distinct properties from Armor's *RegenMod family above — Clothing
    // items roll ArmorHealthMod/ArmorManaMod/ArmorStaminaMod instead, per real item snapshots).
    public double? ArmorHealthMod { get; set; }
    public double? ArmorManaMod { get; set; }
    public double? ArmorStaminaMod { get; set; }

    // Jewelry's mods — Gear* rating PropertyInts distinct from the GearRatingProperties list used
    // for the generic Properties tooltip (LootGenerationFactory_Jewelry.cs: Rings roll CritDamage
    // or CritDamageResist; Bracelets roll Damage or DamageResist; Necklaces/Amulets roll
    // HealingBoost or MaxHealth).
    public int? GearCritDamage { get; set; }
    public int? GearCritDamageResist { get; set; }
    public int? GearDamage { get; set; }
    public int? GearDamageResist { get; set; }
    public int? GearHealingBoost { get; set; }
    public int? GearMaxHealth { get; set; }

    // Sigil trinket stats.
    public double? SigilTriggerChance { get; set; }
    public double? SigilCooldown { get; set; }
    public double? SigilManaReserved { get; set; }
    public double? SigilStaminaReserved { get; set; }
    public double? SigilHealthReserved { get; set; }
    public int? SigilCurrentLevel { get; set; }
    public int? SigilMaxLevel { get; set; }

    // Salvage bag stats.
    public List<string> SalvageTargetTypes { get; set; } = new();
    public string? SalvageMaterial { get; set; }
    public double? SalvageWorkmanship { get; set; }
    public int? SalvageUnits { get; set; }
}
