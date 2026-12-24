using System.Collections.Generic;

namespace ACE.Server.Factories;

/// <summary>
/// How often a Sigil Trinket's effect is meant to trigger. Stored on the trinket (PropertyInt.SigilTrinketPace) as the pace
/// it was rolled for, so it can be moved to another range if its effect's pace changes.
/// </summary>
public enum SigilTrinketPaceType
{
    /// <summary>
    /// Almost always triggers when it's ready: small effects, and effects that wait for something rare
    /// </summary>
    Fast = 1,

    Standard = 2,

    /// <summary>
    /// One big moment
    /// </summary>
    Long = 3,
}

/// <summary>
/// The ranges a pace gives a trinket. Each pace's shortest cooldown is the previous pace's longest. Loot rolls,
/// Stabilization, level ups and Gearcrafting all read them from here. See daralet-design/combat/sigil-trinkets.md.
/// </summary>
internal sealed record SigilTrinketPace(
    SigilTrinketPaceType Type,
    double MinCooldown,
    double MaxCooldown,
    double MinChance,
    double MaxChance,
    // how many times a new trinket can trigger before it needs recharging, against Standard
    double UsesMultiplier,
    // the share of the reserved vitals a Siphon trigger gives back, so every pace gives back about as much over time
    double SiphonShare
)
{
    public static readonly SigilTrinketPace Fast = new(SigilTrinketPaceType.Fast, 5, 10, 0.75, 1.0, 2, 0.5);
    public static readonly SigilTrinketPace Standard = new(SigilTrinketPaceType.Standard, 10, 20, 0.50, 0.75, 1, 1.0);
    public static readonly SigilTrinketPace Long = new(SigilTrinketPaceType.Long, 20, 40, 0.75, 1.0, 0.5, 2.0);

    public static readonly IReadOnlyList<SigilTrinketPace> All = [Fast, Standard, Long];

    /// <summary>
    /// The shortest cooldown that level ups and Hematite can reach: half the best roll
    /// </summary>
    public double CooldownFloor => MinCooldown / 2;

    /// <summary>
    /// The uses a trinket gains from a level up, and from each pulse of a mana field
    /// </summary>
    public int UsesPerLevel => (int)(50 * UsesMultiplier);
}
