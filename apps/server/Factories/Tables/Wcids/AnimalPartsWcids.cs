using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Common;
using CreatureType = ACE.Entity.Enum.CreatureType;
using ACE.Server.Factories.Enum;

namespace ACE.Server.Factories.Tables.Wcids;

/// <summary>
/// The creature part families. Each family is one line of items in four qualities.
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
    Feather,
}

/// <summary>
/// Rolls the creature part an Animal Parts death treasure drops. The dying creature's type picks the family
/// (docs/blacksmithing-split.md, "Which creatures drop which part"); the tier picks the quality.
/// </summary>
public static class AnimalPartsWcids
{
    /// <summary>
    /// Each family's items, low to top quality. Tiers 1-2 drop the first, 3-4 the second, 5-6 the third, 7-8 the fourth.
    /// </summary>
    private static readonly Dictionary<AnimalPartFamily, WeenieClassName[]> FamilyItems = new()
    {
        [AnimalPartFamily.Meat] = [WeenieClassName.meat_gristly, WeenieClassName.meat_normal, WeenieClassName.meat_tender, WeenieClassName.meat_choice],
        [AnimalPartFamily.Bones] = [WeenieClassName.animalbone_cracked, WeenieClassName.animalbone_normal, WeenieClassName.animalbone_solid, WeenieClassName.animalbone_pristine],
        [AnimalPartFamily.Hide] = [WeenieClassName.beasthide_tattered, WeenieClassName.beasthide_normal, WeenieClassName.beasthide_sturdy, WeenieClassName.beasthide_rugged],
        [AnimalPartFamily.Chitin] = [WeenieClassName.chitin_brittle, WeenieClassName.chitin_normal, WeenieClassName.chitin_hardened, WeenieClassName.chitin_flawless],
        [AnimalPartFamily.CrystalSplinter] = [WeenieClassName.crystalsplinter_cloudy, WeenieClassName.crystalsplinter_normal, WeenieClassName.crystalsplinter_clear, WeenieClassName.crystalsplinter_flawless],
        [AnimalPartFamily.GolemRubble] = [WeenieClassName.golemrubble_crumbling, WeenieClassName.golemrubble_normal, WeenieClassName.golemrubble_dense, WeenieClassName.golemrubble_heavy],
        [AnimalPartFamily.SpiritResidue] = [WeenieClassName.spiritresidue_faint, WeenieClassName.spiritresidue_normal, WeenieClassName.spiritresidue_potent, WeenieClassName.spiritresidue_pure],
        [AnimalPartFamily.BeastSinew] = [WeenieClassName.beastsinew_frayed, WeenieClassName.beastsinew_normal, WeenieClassName.beastsinew_tough, WeenieClassName.beastsinew_supple],
        [AnimalPartFamily.Feather] = [WeenieClassName.feather_ragged, WeenieClassName.feather_normal, WeenieClassName.feather_sleek, WeenieClassName.feather_immaculate],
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
            CreatureType.Monouga, CreatureType.Ursuin, CreatureType.Burun,
        ],
        [AnimalPartFamily.Feather] = [CreatureType.Chicken, CreatureType.Penguin, CreatureType.Zefir, CreatureType.Fiun],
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
    /// The family's item for a loot tier: tiers 1-2 the lowest quality, up to 7-8 the top.
    /// </summary>
    public static WeenieClassName GetItem(AnimalPartFamily family, int tier)
    {
        tier = Math.Clamp(tier, 1, 8);

        return FamilyItems[family][(tier - 1) / 2];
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

    public static bool Contains(WeenieClassName wcid)
    {
        return _combined.Contains(wcid);
    }
}
