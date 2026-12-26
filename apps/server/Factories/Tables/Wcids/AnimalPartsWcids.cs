using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Common;
using CreatureType = ACE.Entity.Enum.CreatureType;
using ACE.Server.Factories.Enum;

namespace ACE.Server.Factories.Tables.Wcids;

/// <summary>
/// The crafting material families. Each family is one line of items in seven tiers.
/// </summary>
public enum AnimalPartFamily
{
    Meat,
    Bones,
    Hide,
    Chitin,
    CrystalSplinter,
    GolemRubble,
    SpiritResidue,
    BeastSinew,
    Wing,
}

/// <summary>
/// Rolls the creature part an Animal Parts death treasure drops. The dying creature's type picks the family
/// (daralet-design/crafting/blacksmithing-split.md, "Which creatures drop which part"); the tier picks the quality.
/// </summary>
public static class AnimalPartsWcids
{
    /// <summary>
    /// Each family's items, tier 1 to tier 7. Loot tiers 1 and 2 both drop tier 1; above that, loot tier N drops tier N - 1.
    /// </summary>
    private static readonly Dictionary<AnimalPartFamily, WeenieClassName[]> FamilyItems = new()
    {
        [AnimalPartFamily.Hide] =
        [
            WeenieClassName.beasthide_tattered, WeenieClassName.beasthide_worn, WeenieClassName.beasthide_normal, WeenieClassName.beasthide_thick, WeenieClassName.beasthide_sturdy, WeenieClassName.beasthide_tough, WeenieClassName.beasthide_rugged,
        ],
        [AnimalPartFamily.Bones] =
        [
            WeenieClassName.animalbone_cracked, WeenieClassName.animalbone_chipped, WeenieClassName.animalbone_normal, WeenieClassName.animalbone_sound, WeenieClassName.animalbone_solid, WeenieClassName.animalbone_hefty, WeenieClassName.animalbone_pristine,
        ],
        [AnimalPartFamily.Meat] =
        [
            WeenieClassName.meat_gristly, WeenieClassName.meat_stringy, WeenieClassName.meat_normal, WeenieClassName.meat_lean, WeenieClassName.meat_tender, WeenieClassName.meat_marbled, WeenieClassName.meat_choice,
        ],
        [AnimalPartFamily.Chitin] =
        [
            WeenieClassName.chitin_brittle, WeenieClassName.chitin_thin, WeenieClassName.chitin_normal, WeenieClassName.chitin_ridged, WeenieClassName.chitin_hardened, WeenieClassName.chitin_armored, WeenieClassName.chitin_flawless,
        ],
        [AnimalPartFamily.CrystalSplinter] =
        [
            WeenieClassName.crystalsplinter_cloudy, WeenieClassName.crystalsplinter_hazy, WeenieClassName.crystalsplinter_normal, WeenieClassName.crystalsplinter_bright, WeenieClassName.crystalsplinter_clear, WeenieClassName.crystalsplinter_gleaming, WeenieClassName.crystalsplinter_flawless,
        ],
        [AnimalPartFamily.GolemRubble] =
        [
            WeenieClassName.golemrubble_crumbling, WeenieClassName.golemrubble_loose, WeenieClassName.golemrubble_normal, WeenieClassName.golemrubble_compact, WeenieClassName.golemrubble_dense, WeenieClassName.golemrubble_weighty, WeenieClassName.golemrubble_heavy,
        ],
        [AnimalPartFamily.SpiritResidue] =
        [
            WeenieClassName.spiritresidue_faint, WeenieClassName.spiritresidue_wispy, WeenieClassName.spiritresidue_normal, WeenieClassName.spiritresidue_lingering, WeenieClassName.spiritresidue_potent, WeenieClassName.spiritresidue_vivid, WeenieClassName.spiritresidue_pure,
        ],
        [AnimalPartFamily.BeastSinew] =
        [
            WeenieClassName.beastsinew_frayed, WeenieClassName.beastsinew_slack, WeenieClassName.beastsinew_normal, WeenieClassName.beastsinew_taut, WeenieClassName.beastsinew_tough, WeenieClassName.beastsinew_corded, WeenieClassName.beastsinew_supple,
        ],
        [AnimalPartFamily.Wing] =
        [
            WeenieClassName.wing_torn, WeenieClassName.wing_creased, WeenieClassName.wing_veined, WeenieClassName.wing_translucent, WeenieClassName.wing_shimmering, WeenieClassName.wing_iridescent, WeenieClassName.wing_gossamer,
        ],
    };

    private static readonly CreatureType[] Rabbits =
    [
        CreatureType.Rabbit, CreatureType.Bunny, CreatureType.BleachedRabbit, CreatureType.NastyRabbit, CreatureType.GrimacingRabbit,
    ];

    private static readonly CreatureType[] MeatCreatures =
    [
        CreatureType.Tusker, CreatureType.Auroch, CreatureType.Cow, CreatureType.Mattekar, CreatureType.Ursuin,
        .. Rabbits,
        CreatureType.Rat, CreatureType.Monouga, CreatureType.Shreth, CreatureType.Gromnie, CreatureType.Armoredillo,
        CreatureType.Reedshark, CreatureType.ShallowsShark, CreatureType.Burun, CreatureType.Chicken, CreatureType.Penguin,
        CreatureType.Niffis, CreatureType.Mukkir,
    ];

    /// <summary>
    /// Which creature types drop each family. A creature in several families rolls among them equally.
    /// </summary>
    private static readonly Dictionary<AnimalPartFamily, CreatureType[]> FamilyCreatures = new()
    {
        [AnimalPartFamily.Meat] = MeatCreatures,
        [AnimalPartFamily.Bones] = [CreatureType.Undead, CreatureType.Skeleton, .. MeatCreatures],
        [AnimalPartFamily.Hide] =
        [
            CreatureType.Tusker, CreatureType.Auroch, CreatureType.Cow, CreatureType.Mattekar, CreatureType.Ursuin,
            .. Rabbits,
            CreatureType.Rat, CreatureType.Monouga, CreatureType.Shreth, CreatureType.Gromnie, CreatureType.Burun,
            CreatureType.Mukkir, CreatureType.Margul,
        ],
        [AnimalPartFamily.Chitin] =
        [
            CreatureType.Olthoi, CreatureType.OlthoiLarvae, CreatureType.ParadoxOlthoi, CreatureType.Armoredillo,
            CreatureType.Reedshark, CreatureType.ShallowsShark, CreatureType.Niffis, CreatureType.Grievver,
            CreatureType.Chittick, CreatureType.PhyntosWasp, CreatureType.Mite, CreatureType.Sclavus,
            CreatureType.Slithis, CreatureType.Remoran, CreatureType.Thrungus,
        ],
        [AnimalPartFamily.CrystalSplinter] = [CreatureType.Crystal, CreatureType.Statue, CreatureType.Idol],
        [AnimalPartFamily.GolemRubble] = [CreatureType.Golem, CreatureType.Rockslide, CreatureType.GearKnight, CreatureType.EnchantedArms],
        [AnimalPartFamily.SpiritResidue] =
        [
            CreatureType.Ghost, CreatureType.Apparition, CreatureType.Energy, CreatureType.Wisp,
            CreatureType.Elemental, CreatureType.FireElemental, CreatureType.FrostElemental,
            CreatureType.LightningElemental, CreatureType.AcidElemental,
        ],
        [AnimalPartFamily.BeastSinew] =
        [
            CreatureType.Tusker, CreatureType.Auroch, CreatureType.Mattekar, CreatureType.Shreth,
            CreatureType.Monouga, CreatureType.Ursuin, CreatureType.Burun, CreatureType.Knathtead,
        ],
        // Birds (Chicken, Penguin, Fiun) get a Feather family with the expansion
        [AnimalPartFamily.Wing] = [CreatureType.Zefir, CreatureType.PhyntosWasp],
    };

    /// <summary>
    /// Humanoids drop no animal parts (they drop found recipes instead).
    /// </summary>
    private static readonly HashSet<CreatureType> Humanoids =
    [
        CreatureType.Banderling, CreatureType.Drudge, CreatureType.Mosswart, CreatureType.Lugian,
        CreatureType.GotrokLugian, CreatureType.Tumerok, CreatureType.AunTumerok, CreatureType.HeaTumerok,
        CreatureType.Human, CreatureType.AlteredHuman, CreatureType.Empyrean, CreatureType.ViamontianKnight,
    ];

    /// <summary>
    /// True for the humanoid creature types: they drop found recipes, not animal parts
    /// </summary>
    public static bool IsHumanoid(CreatureType? creatureType)
    {
        return creatureType != null && Humanoids.Contains(creatureType.Value);
    }

    /// <summary>
    /// Creatures that aren't placed yet (and parts rolled with no creature) keep the old random hide, meat or bone.
    /// </summary>
    private static readonly AnimalPartFamily[] DefaultFamilies = [AnimalPartFamily.Hide, AnimalPartFamily.Meat, AnimalPartFamily.Bones];

    private static readonly Dictionary<CreatureType, AnimalPartFamily[]> CreatureFamilies = BuildCreatureFamilies();

    private static readonly HashSet<WeenieClassName> _combined = FamilyItems.Values.SelectMany(items => items).ToHashSet();

    private static Dictionary<CreatureType, AnimalPartFamily[]> BuildCreatureFamilies()
    {
        var result = new Dictionary<CreatureType, List<AnimalPartFamily>>();

        foreach (var (family, creatures) in FamilyCreatures)
        {
            foreach (var creature in creatures)
            {
                if (!result.TryGetValue(creature, out var families))
                {
                    families = [];
                    result[creature] = families;
                }

                if (!families.Contains(family))
                {
                    families.Add(family);
                }
            }
        }

        return result.ToDictionary(entry => entry.Key, entry => entry.Value.ToArray());
    }

    /// <summary>
    /// The families a creature type can drop: empty for humanoids, hide/meat/bone for types not placed yet.
    /// </summary>
    public static IReadOnlyList<AnimalPartFamily> GetFamilies(CreatureType? creatureType)
    {
        if (creatureType == null)
        {
            return DefaultFamilies;
        }

        if (Humanoids.Contains(creatureType.Value))
        {
            return [];
        }

        if (CreatureFamilies.TryGetValue(creatureType.Value, out var families))
        {
            return families;
        }

        return DefaultFamilies;
    }

    /// <summary>
    /// The family's item for a loot tier (0-7): tiers 0 and 1 the tier-1 item, then one material tier per loot tier.
    /// </summary>
    public static WeenieClassName GetItem(AnimalPartFamily family, int tier)
    {
        return FamilyItems[family][GetMaterialTier(tier) - 1];
    }

    /// <summary>
    /// The material tier (1-7) a loot tier (0-7) drops.
    /// </summary>
    public static int GetMaterialTier(int lootTier)
    {
        return Math.Clamp(lootTier, 1, 7);
    }

    /// <summary>
    /// Rolls a part for a dying creature. Returns undef (no drop) for creatures that drop no parts.
    /// </summary>
    public static WeenieClassName Roll(int tier, CreatureType? creatureType = null)
    {
        var families = GetFamilies(creatureType);

        if (families.Count == 0)
        {
            return WeenieClassName.undef;
        }

        var family = families[ThreadSafeRandom.Next(0, families.Count - 1)];

        return GetItem(family, tier);
    }

    /// <summary>
    /// The death treasure profile that drops only creature parts (item profile 19, 1-3 parts).
    /// </summary>
    public const uint PartsOnlyDeathTreasure = 10037;

    /// <summary>
    /// The item profile of the parts-only death treasures (10035-10039).
    /// </summary>
    public const int PartsItemProfile = 19;

    private static readonly HashSet<AnimalPartFamily> PartsOnlyFamilies =
    [
        AnimalPartFamily.CrystalSplinter, AnimalPartFamily.GolemRubble, AnimalPartFamily.SpiritResidue,
    ];

    /// <summary>
    /// Crystals, golems, spirits and the like drop only their parts: no generated loot.
    /// Their create-list drops (golem hearts, pyreal motes) are untouched.
    /// </summary>
    public static bool IsPartsOnly(CreatureType? creatureType)
    {
        return GetFamilies(creatureType).Any(PartsOnlyFamilies.Contains);
    }

    /// <summary>
    /// Creatures placed in a part family that keep their normal loot roll one extra part on top.
    /// </summary>
    public static bool GetsBonusPart(CreatureType? creatureType)
    {
        return creatureType != null && CreatureFamilies.ContainsKey(creatureType.Value)
            && !Humanoids.Contains(creatureType.Value) && !IsPartsOnly(creatureType);
    }

    /// <summary>
    /// The loot tier a creature's level is in, for creatures that have no tier of their own
    /// </summary>
    public static int GetTierFromLevel(int level) =>
        level switch
        {
            >= 100 => 7,
            >= 75 => 6,
            >= 50 => 5,
            >= 40 => 4,
            >= 30 => 3,
            >= 20 => 2,
            >= 10 => 1,
            _ => 0,
        };

    public static bool Contains(WeenieClassName wcid)
    {
        return _combined.Contains(wcid);
    }
}
