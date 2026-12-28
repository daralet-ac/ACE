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
/// Gear made from the body parts of Olthoi North. Each worn piece carries the opposite of its olthoi's debuff, everywhere
/// and for every tier, once for each armor slot it counts for, so a full set is worth about the same in every weight class. Pieces of different kinds are worth mixing, so there is no set bonus.
/// </summary>
public static class OlthoiGear
{
    /// <summary>
    /// Worker: maximum stamina and mana
    /// </summary>
    public const double StaminaAndManaModPerSlot = 0.005;

    /// <summary>
    /// Noble: maximum health
    /// </summary>
    public const double HealthModPerSlot = 0.01;

    /// <summary>
    /// Soldier: piercing damage taken. Lancer: acid damage taken.
    /// </summary>
    public const double DamageReductionPerSlot = 0.01;

    public static OlthoiGearKind? GetKind(WorldObject item)
    {
        var kind = item?.GetProperty(PropertyInt.OlthoiGearKind);

        return kind != null && Enum.IsDefined((OlthoiGearKind)kind.Value) ? (OlthoiGearKind)kind.Value : null;
    }

    private static int GetSlots(WorldObject item) => item.ArmorSlots ?? 1;

    /// <summary>
    /// The armor slots that pieces of this kind count for
    /// </summary>
    public static int CountSlots(IEnumerable<WorldObject> items, OlthoiGearKind kind) =>
        items.Where(item => GetKind(item) == kind).Sum(GetSlots);

    private static int CountWornSlots(Creature wearer, OlthoiGearKind kind) =>
        wearer is Player player ? CountSlots(player.EquippedObjects.Values, kind) : 0;

    public static double GetHealthMod(Creature wearer) => HealthModPerSlot * CountWornSlots(wearer, OlthoiGearKind.Noble);

    public static double GetStaminaAndManaMod(Creature wearer) => StaminaAndManaModPerSlot * CountWornSlots(wearer, OlthoiGearKind.Worker);

    /// <summary>
    /// The share of a damage type's damage the wearer takes, with the pieces they wear
    /// </summary>
    public static double GetDamageMod(Creature wearer, DamageType damageType) =>
        damageType switch
        {
            DamageType.Pierce => GetDamageMod(CountWornSlots(wearer, OlthoiGearKind.Soldier)),
            DamageType.Acid => GetDamageMod(CountWornSlots(wearer, OlthoiGearKind.Lancer)),
            _ => 1.0,
        };

    public static double GetDamageMod(int slots) => 1.0 - DamageReductionPerSlot * slots;

    private static string GetEffectText(OlthoiGearKind kind, int slots) =>
        kind switch
        {
            OlthoiGearKind.Worker => $"{StaminaAndManaModPerSlot * slots * 100:0.#}% more maximum stamina and mana",
            OlthoiGearKind.Soldier => $"{DamageReductionPerSlot * slots * 100:0.#}% less piercing damage taken",
            OlthoiGearKind.Lancer => $"{DamageReductionPerSlot * slots * 100:0.#}% less acid damage taken",
            _ => $"{HealthModPerSlot * slots * 100:0.#}% more maximum health",
        };

    /// <summary>
    /// The piece's entry in the appraisal's Additional Properties list and its Property Descriptions line, or null
    /// </summary>
    public static (string Name, string Description)? GetAppraisalProperty(WorldObject item)
    {
        var kind = GetKind(item);

        return kind == null
            ? null
            : ($"Olthoi {kind}", $"~ Olthoi {kind}: {GetEffectText(kind.Value, GetSlots(item))}. Pieces add up.\n");
    }
}
