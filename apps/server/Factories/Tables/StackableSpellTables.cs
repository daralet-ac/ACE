using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Entity.Enum;

namespace ACE.Server.Factories.Tables;

public static class StackableSpellTables
{
    public enum StackableSpellType
    {
        None,
        OlthoiNorth
    }

    public static SpellId[] OlthoiNorthDebuffs =
    {
        SpellId.OlthoiStaminaDebuff,
        SpellId.OlthoiManaDebuff,
        SpellId.OlthoiHealthDebuff,
        SpellId.OlthoiDefenseDebuff,
        SpellId.OlthoiAcidVulnerability
    };

    /// <summary>
    /// The debuffs that lower a maximum. Each stack takes its share of what is left, so the penalty never reaches 100%.
    /// </summary>
    public static bool IsCompounding(SpellId spellId) =>
        spellId is SpellId.OlthoiStaminaDebuff or SpellId.OlthoiManaDebuff or SpellId.OlthoiHealthDebuff;

    /// <summary>
    /// The pure olthoi acids are fellowship spells in the client's data, but only the player who drinks one is affected
    /// </summary>
    public static bool IgnoresFellowship(SpellId spellId) => OlthoiNorthDebuffs.Contains(spellId);

    /// <param name="addedStacks">The enchantment's SpellStacks, which is 0 with one stack</param>
    public static float CompoundedStatMod(float statModVal, uint addedStacks) =>
        (float)Math.Pow(statModVal, addedStacks + 1);

    /// <summary>
    /// The stacks a kill counts, when several players with different stacks shared it: the average, weighted by damage dealt
    /// </summary>
    public static double WeightedStacks(IEnumerable<(double Damage, uint Stacks)> damagers)
    {
        var list = damagers.Where(d => d.Damage > 0).ToList();
        var total = list.Sum(d => d.Damage);

        return total <= 0 ? 0 : list.Sum(d => d.Damage * d.Stacks) / total;
    }

    public static uint[] OlthoiNorthCreatureWcids =
    {
        2036000, // worker
        2036001, // soldier
        2036002, // noble
        2036003, // lancer
        2036004, // grub
        2036005, // eviscerator
        2036050, // worker (niffis)
        2036051, // worker (gromnie)
        2036052, // sea gromnie
        2036053, // worker (wanderer)
        2036054, // soldier (wanderer)
        2036055, // noble (wanderer)
        2036056, // lancer (wanderer)
        2044204, // lancer (Hold the Standard)
        2044205, // the Hill-Breaker
        2044238, // soldier (The Broken Chain)
        2044239, // worker (The Broken Chain)
        2044240, // the Overseer
        2044241, // the Overseer, alarmed
        2044242, // the Overseer, enraged
        2044266, // soldier hatchling (Cull the Brood)
        2044267, // noble hatchling
        2044268, // nurse
        2044269, // soldier, molted
        2044270, // noble, molted
        2044272, // the Brood Tender
        2044273, // the Brood Tender, fed
        2044274, // the Brood Tender, glutted
        2044339, // worker (The False Queen)
        2044340, // soldier (The False Queen)
        2044341, // worker, maddened
        2044342, // soldier, maddened
        2044346, // the Undeceived
        2044347, // the Undeceived, greater
        2044400, // worker (the Assault, north)
        2044401, // soldier (the Assault, north)
        2044402, // worker (the Assault, south)
        2044403, // soldier (the Assault, south)
        2044404, // worker (the Assault, west)
        2044405, // soldier (the Assault, west)
        2044410, // Matron Guard
    };
}
