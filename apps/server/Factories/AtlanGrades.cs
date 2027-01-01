using System;

namespace ACE.Server.Factories;

/// <summary>
/// How good an Atlan weapon came out of the forge (PropertyInt.AtlanGrade)
/// </summary>
public enum AtlanGrade
{
    None = 0,
    Fine = 1,
    Superior = 2,
    Peerless = 3,
}

/// <summary>
/// What each Atlan grade can roll, kept free of WorldObject so it can be unit tested. A quest weapon's roll normally
/// starts in the middle of its range; an Atlan weapon's starts and ends where its grade does, so a Superior always
/// beats a Fine.
/// </summary>
public static class AtlanGrades
{
    /// <summary>
    /// The best attack, defense and magic skill mods an Atlan weapon can roll
    /// </summary>
    public const double ModMaximum = 0.25;

    public const double SpellcraftMaximum = 500;

    /// <summary>
    /// Which ranges a weapon's rolls follow (PropertyInt.AtlanRollVersion). One without it rolled in the first, wider
    /// ranges, from 75% of the best damage.
    /// </summary>
    public const int RollVersion = 2;

    /// <summary>
    /// The share of the best roll each grade rolls between, for every stat
    /// </summary>
    public static (double Low, double High) GetBand(AtlanGrade grade)
    {
        return grade switch
        {
            AtlanGrade.Peerless => (0.95, 1.0),
            AtlanGrade.Superior => (0.90, 0.95),
            _ => (0.85, 0.90),
        };
    }

    /// <summary>
    /// What a stat rolls between at a grade. neutral is the value that gives no bonus, such as 1 for a critical
    /// multiplier, so the shares are of the bonus itself.
    /// </summary>
    public static (double Low, double High) GetRange(AtlanGrade grade, double best, double neutral = 0)
    {
        var band = GetBand(grade);

        return (neutral + (best - neutral) * band.Low, neutral + (best - neutral) * band.High);
    }

    /// <summary>
    /// What a stat rolled between in the first ranges. Damage started in the middle of loot's range, the rest at its
    /// bottom.
    /// </summary>
    public static (double Low, double High) GetFirstRange(AtlanGrade grade, double minimum, double maximum)
    {
        var (low, high) = grade switch
        {
            AtlanGrade.Peerless => (0.8, 1.0),
            AtlanGrade.Superior => (0.4, 0.8),
            _ => (0.0, 0.4),
        };

        return (minimum + (maximum - minimum) * low, minimum + (maximum - minimum) * high);
    }

    /// <summary>
    /// The attack, defense and magic skill mods each grade rolled between in the first ranges
    /// </summary>
    public static (double Low, double High) GetFirstModRange(AtlanGrade grade)
    {
        return grade switch
        {
            AtlanGrade.Peerless => (0.23, 0.25),
            AtlanGrade.Superior => (0.20, 0.23),
            _ => (0.15, 0.20),
        };
    }

    /// <summary>
    /// Moves a value to the same place in another range. Never lowers it.
    /// </summary>
    public static double Move(double value, (double Low, double High) from, (double Low, double High) to)
    {
        return Math.Max(value, Roll(to, (value - from.Low) / (from.High - from.Low)));
    }

    /// <summary>
    /// Where a roll of 0 to 1 lands in a range
    /// </summary>
    public static double Roll((double Low, double High) range, double roll)
    {
        return range.Low + (range.High - range.Low) * Math.Clamp(roll, 0, 1);
    }

    /// <summary>
    /// The elemental cleaving a stone gives, as ResistanceModifier holds it
    /// </summary>
    public static double GetElementalCleaving(AtlanGrade grade)
    {
        return grade switch
        {
            AtlanGrade.Peerless => 0.30,
            AtlanGrade.Superior => 0.27,
            _ => 0.24,
        };
    }

    /// <summary>
    /// The mana a bolt takes from the weapon: less the more its wielder raises the chance, so a weapon that casts more
    /// often doesn't run dry sooner
    /// </summary>
    public static double GetBoltManaCost(double chanceMultiplier)
    {
        const double baseCost = 10;

        return baseCost / Math.Max(1, chanceMultiplier);
    }
}
