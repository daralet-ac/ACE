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
    /// The attack, defense and magic skill mods an Atlan weapon rolls between, over all grades
    /// </summary>
    public const double ModMinimum = 0.15;
    public const double ModMaximum = 0.25;

    public const double SpellcraftMinimum = 300;
    public const double SpellcraftMaximum = 500;

    /// <summary>
    /// The part of loot's own range each grade rolls in, for damage, the special property, the bolt's chance and
    /// spellcraft
    /// </summary>
    public static (double Low, double High) GetBand(AtlanGrade grade)
    {
        return grade switch
        {
            AtlanGrade.Peerless => (0.8, 1.0),
            AtlanGrade.Superior => (0.4, 0.8),
            _ => (0.0, 0.4),
        };
    }

    /// <summary>
    /// The part of ModMinimum to ModMaximum each grade rolls in: 15-20%, 20-23% and 23-25%
    /// </summary>
    public static (double Low, double High) GetModBand(AtlanGrade grade)
    {
        return grade switch
        {
            AtlanGrade.Peerless => (0.8, 1.0),
            AtlanGrade.Superior => (0.5, 0.8),
            _ => (0.0, 0.5),
        };
    }

    /// <summary>
    /// The stretch of a stat's full range that a band covers
    /// </summary>
    public static (double Low, double High) GetRange((double Low, double High) band, double minimum, double maximum)
    {
        return (minimum + (maximum - minimum) * band.Low, minimum + (maximum - minimum) * band.High);
    }

    /// <summary>
    /// The stretch of a damage range that a band covers. Damage starts in the middle of loot's range, as every quest
    /// weapon's does, so the grades split the better half: 75-85%, 85-95% and 95-100% of the best melee damage.
    /// </summary>
    public static (double Low, double High) GetMainStatRange((double Low, double High) band, double minimum, double maximum)
    {
        return GetRange(band, (minimum + maximum) / 2, maximum);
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
            AtlanGrade.Superior => 0.22,
            _ => 0.15,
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
