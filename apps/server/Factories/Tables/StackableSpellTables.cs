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
    };
}
