using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;

namespace ACE.Server.WorldObjects;

/// <summary>
/// Which olthoi a piece of gear was made from, set by PropertyInt.OlthoiGearKind
/// </summary>
public enum OlthoiGearKind
{
    Worker = 1,
    Soldier = 2,
    Lancer = 3,
    Noble = 4,
}

/// <summary>
/// Gear made from the body parts of Olthoi North. Each worn piece, armor or weapon, carries the opposite of its olthoi's
/// debuff, everywhere and for every tier. Pieces of different kinds are worth mixing, so there is no set bonus.
/// </summary>
public static class OlthoiGear
{
    /// <summary>
    /// Worker: maximum stamina and mana. Noble: maximum health.
    /// </summary>
    public const double VitalModPerPiece = 0.005;

    /// <summary>
    /// Soldier: piercing damage taken. Lancer: acid damage taken.
    /// </summary>
    public const double DamageReductionPerPiece = 0.01;

    public static OlthoiGearKind? GetKind(WorldObject item)
    {
        var kind = item?.GetProperty(PropertyInt.OlthoiGearKind);

        return kind != null && Enum.IsDefined((OlthoiGearKind)kind.Value) ? (OlthoiGearKind)kind.Value : null;
    }

    public static int Count(IEnumerable<WorldObject> items, OlthoiGearKind kind) => items.Count(item => GetKind(item) == kind);

    private static int CountWorn(Creature wearer, OlthoiGearKind kind) =>
        wearer is Player player ? Count(player.EquippedObjects.Values, kind) : 0;

    public static double GetHealthMod(Creature wearer) => VitalModPerPiece * CountWorn(wearer, OlthoiGearKind.Noble);

    public static double GetStaminaAndManaMod(Creature wearer) => VitalModPerPiece * CountWorn(wearer, OlthoiGearKind.Worker);

    /// <summary>
    /// The share of a damage type's damage the wearer takes, with the pieces they wear
    /// </summary>
    public static double GetDamageMod(Creature wearer, DamageType damageType) =>
        damageType switch
        {
            DamageType.Pierce => GetDamageMod(CountWorn(wearer, OlthoiGearKind.Soldier)),
            DamageType.Acid => GetDamageMod(CountWorn(wearer, OlthoiGearKind.Lancer)),
            _ => 1.0,
        };

    public static double GetDamageMod(int pieces) => 1.0 - DamageReductionPerPiece * pieces;

    private static string GetEffectText(OlthoiGearKind kind) =>
        kind switch
        {
            OlthoiGearKind.Worker => "0.5% more maximum stamina and mana",
            OlthoiGearKind.Soldier => "1% less piercing damage taken",
            OlthoiGearKind.Lancer => "1% less acid damage taken",
            _ => "0.5% more maximum health",
        };

    /// <summary>
    /// The piece's entry in the appraisal's Additional Properties list and its Property Descriptions line, or null
    /// </summary>
    public static (string Name, string Description)? GetAppraisalProperty(WorldObject item)
    {
        var kind = GetKind(item);

        return kind == null
            ? null
            : ($"Olthoi {kind}", $"~ Olthoi {kind}: {GetEffectText(kind.Value)}, for each piece worn.\n");
    }
}
