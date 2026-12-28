using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.MarketApi;
using ACE.Server.WorldObjects;

namespace ACE.Server.Entity.PlayerUi;

/// <summary>
/// Completes the Market API's list of an item's properties (MarketListing.Properties) with what appraisal's Additional
/// Properties and Property Descriptions have (AppraiseInfo) and a listing's description doesn't.
/// </summary>
internal static class PlayerUiProperties
{
    /// <summary>The armor imbues that count 1% for each armor slot, which appraisal writes as a numeral.</summary>
    private static readonly (ImbuedEffectType Effect, string Name)[] SlotImbues =
    [
        (ImbuedEffectType.ReducedPhysicalDamageTaken, "Armor Tempering"),
        (ImbuedEffectType.ReducedMagicalDamageTaken, "Ward Tempering"),
        (ImbuedEffectType.ReducedCriticalHitChance, "Critical Resistance"),
        (ImbuedEffectType.ReducedCriticalDamageTaken, "Critical Damage Resistance"),
    ];

    public static List<string> Complete(IEnumerable<string> listed, WorldObject item)
    {
        var properties = listed.ToList();

        AddJewelRatings(properties, item);

        var imbued = item.GetProperty(PropertyInt.ImbuedEffect) ?? 0;
        foreach (var (effect, name) in SlotImbues)
        {
            if (imbued == (int)effect)
            {
                Replace(properties, name, $"{name} {MarketRepository.ToRoman(item.GetProperty(PropertyInt.ArmorSlots) ?? 1)}");
            }
        }

        if (item.GetProperty(PropertyInt.SlayerCreatureType) is { } slayer && item.GetProperty(PropertyFloat.SlayerDamageBonus) > 1.0)
        {
            properties.Add($"{(CreatureType)slayer} Slayer");
        }

        if (item.GetProperty(PropertyBool.AttuneOnEquip) ?? false)
        {
            properties.Add("Attune-on-Equip");
        }

        if (item.GetProperty(PropertyBool.AccountAttuned) ?? false)
        {
            properties.Add("Account-attuned");
        }

        return properties;
    }

    /// <summary>
    /// A rating counts what the item's socketed jewels give as well as its own (AppraiseInfo.SetGearRatingText), and a
    /// jewel can give one the item hasn't got.
    /// </summary>
    private static void AddJewelRatings(List<string> properties, WorldObject item)
    {
        if (!(item.JewelSockets > 0))
        {
            return;
        }

        foreach (var (property, name) in MarketRepository.GearRatingProperties)
        {
            var rating = Enum.Parse<PropertyInt>(property);
            var fromJewels = WorldObject.GetJewelRating(item, rating);

            if (fromJewels > 0)
            {
                var own = item.GetProperty(rating) ?? 0;
                Replace(properties, $"{name} {MarketRepository.ToRoman(own)}", $"{name} {MarketRepository.ToRoman(own + fromJewels)}");
            }
        }
    }

    /// <summary>Puts one property in another's place, or at the end when that isn't listed.</summary>
    private static void Replace(List<string> properties, string old, string with)
    {
        var at = properties.IndexOf(old);

        if (at < 0)
        {
            properties.Add(with);
            return;
        }

        properties[at] = with;
    }
}
