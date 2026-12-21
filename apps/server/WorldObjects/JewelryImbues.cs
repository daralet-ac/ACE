using System;
using System.Collections.Generic;
using ACE.Common;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.WorldObjects.Entity;

namespace ACE.Server.WorldObjects;

/// <summary>
/// A Jewelcrafting imbue on a ring, bracelet or necklace (PropertyInt.JewelryImbue). One per piece, on a fully tinkered one.
/// </summary>
public enum JewelryImbue
{
    None = 0,

    /// <summary>
    /// Black Opal: the jewels socketed in this piece are stronger
    /// </summary>
    Resonance = 1,

    /// <summary>
    /// Fire Opal: hour-long food and potion buffs last longer
    /// </summary>
    Afterglow = 2,

    /// <summary>
    /// Sunstone: restores stamina when it runs low
    /// </summary>
    SecondWind = 3,

    /// <summary>
    /// Tourmaline: restores mana when it runs low
    /// </summary>
    DeepWell = 4,
}

/// <summary>
/// What the imbue gems do on jewelry. Weapons and armor get ImbuedEffectTypes from the same gems, which combat never
/// reads from jewelry, so jewelry has effects of its own. Resonance works on its own piece; the other three count once,
/// however many worn pieces have them.
/// </summary>
public static class JewelryImbues
{
    public const float ResonanceMultiplier = 1.25f;
    public const float AfterglowDurationMod = 1.25f;
    public const double RestoreBelowFraction = 0.25;
    public const double RestoreFraction = 0.25;
    public const double RestoreCooldownSeconds = 300;

    public static readonly Dictionary<MaterialType, JewelryImbue> ImbueGems = new()
    {
        { MaterialType.BlackOpal, JewelryImbue.Resonance },
        { MaterialType.FireOpal, JewelryImbue.Afterglow },
        { MaterialType.Sunstone, JewelryImbue.SecondWind },
        { MaterialType.Tourmaline, JewelryImbue.DeepWell },
    };

    // the same underlays these gems give weapons and armor
    private static readonly Dictionary<JewelryImbue, uint> IconUnderlays = new()
    {
        { JewelryImbue.Resonance, 0x06003358 },
        { JewelryImbue.Afterglow, 0x06003357 },
        { JewelryImbue.SecondWind, 0x06003356 },
        { JewelryImbue.DeepWell, 0x06003356 },
    };

    public static bool IsJewelryImbueGem(MaterialType? material)
    {
        return material.HasValue && ImbueGems.ContainsKey(material.Value);
    }

    public static JewelryImbue GetImbue(WorldObject jewelry)
    {
        return (JewelryImbue)(jewelry.GetProperty(PropertyInt.JewelryImbue) ?? 0);
    }

    public static bool HasImbue(WorldObject jewelry, JewelryImbue imbue)
    {
        return imbue != JewelryImbue.None && GetImbue(jewelry) == imbue;
    }

    public static string GetName(JewelryImbue imbue)
    {
        return imbue switch
        {
            JewelryImbue.SecondWind => "Second Wind",
            JewelryImbue.DeepWell => "Deep Well",
            _ => imbue.ToString(),
        };
    }

    /// <summary>
    /// What the imbue does, for the item's appraisal and the recipe book
    /// </summary>
    public static string GetDescription(JewelryImbue imbue)
    {
        var restorePercent = RestoreFraction * 100;
        var belowPercent = RestoreBelowFraction * 100;
        var minutes = RestoreCooldownSeconds / 60;

        return imbue switch
        {
            JewelryImbue.Resonance =>
                $"The jewels socketed in this piece are {(ResonanceMultiplier - 1) * 100:0}% stronger.",
            JewelryImbue.Afterglow =>
                $"Your 1-hour food and potion buffs last {(AfterglowDurationMod - 1) * 100:0}% longer. Wear it when you eat or drink them. Doesn't stack.",
            JewelryImbue.SecondWind =>
                $"Dropping below {belowPercent:0}% stamina restores {restorePercent:0}% of your maximum, once every {minutes:0} minutes. Doesn't stack.",
            JewelryImbue.DeepWell =>
                $"Dropping below {belowPercent:0}% mana restores {restorePercent:0}% of your maximum, once every {minutes:0} minutes. Doesn't stack.",
            _ => "",
        };
    }

    /// <summary>
    /// Imbues the piece and returns the text that finishes the "successfully applies ..." line
    /// </summary>
    public static string Apply(WorldObject jewelry, MaterialType material)
    {
        if (!ImbueGems.TryGetValue(material, out var imbue))
        {
            return "";
        }

        jewelry.SetProperty(PropertyInt.JewelryImbue, (int)imbue);
        jewelry.IconUnderlayId = IconUnderlays[imbue];
        jewelry.SetProperty(PropertyBool.AttuneOnEquip, true);

        return $"imbuing it with {GetName(imbue)}";
    }

    /// <summary>
    /// Whether the creature wears a piece with this imbue that is working: an item that needs mana for its special
    /// properties does nothing without it
    /// </summary>
    public static bool IsWearing(Creature creature, JewelryImbue imbue)
    {
        if (creature == null)
        {
            return false;
        }

        foreach (var item in creature.EquippedObjects.Values)
        {
            if (item.SpecialPropertiesRequireMana && item.ItemCurMana == 0)
            {
                continue;
            }

            if (HasImbue(item, imbue))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Counts a Resonance piece in a jewel effect's strength (Creature.GetJewelEffectRating), which already holds the
    /// piece's plain rating
    /// </summary>
    public static (float BaseScale, float Rating) AddResonance((float BaseScale, float Rating) strength, int jewelRating)
    {
        if (jewelRating <= 0)
        {
            return strength;
        }

        return (ResonanceMultiplier, strength.Rating + jewelRating * (ResonanceMultiplier - 1.0f));
    }

    /// <summary>
    /// The attribute points a ring's jewel gives, +10 and +1 per rating, as whole points
    /// </summary>
    public static int GetAttributeBonus((float BaseScale, float Rating) strength)
    {
        return (int)Math.Round(10 * strength.BaseScale + strength.Rating, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Whether a vital that was just spent or drained should be restored: it fell while under the threshold, and the
    /// cooldown is over
    /// </summary>
    public static bool ShouldRestore(uint current, uint max, double now, double? readyAt)
    {
        return max > 0 && current < max * RestoreBelowFraction && now >= (readyAt ?? 0);
    }

    /// <summary>
    /// Second Wind and Deep Well: called when a player's vital has gone down. Returns true if it restored some.
    /// </summary>
    public static bool TryRestore(Player player, CreatureVital vital)
    {
        JewelryImbue imbue;
        PropertyFloat readyAtProperty;

        switch (vital.Vital)
        {
            case PropertyAttribute2nd.Stamina:
            case PropertyAttribute2nd.MaxStamina:
                imbue = JewelryImbue.SecondWind;
                readyAtProperty = PropertyFloat.SecondWindReadyAt;
                break;
            case PropertyAttribute2nd.Mana:
            case PropertyAttribute2nd.MaxMana:
                imbue = JewelryImbue.DeepWell;
                readyAtProperty = PropertyFloat.DeepWellReadyAt;
                break;
            default:
                return false;
        }

        var max = vital.MaxValue;
        var now = Time.GetUnixTime();

        if (player.IsDead || !ShouldRestore(vital.Current, max, now, player.GetProperty(readyAtProperty)) || !IsWearing(player, imbue))
        {
            return false;
        }

        // set first: the restore below changes the vital too
        player.SetProperty(readyAtProperty, now + RestoreCooldownSeconds);

        var restored = player.UpdateVitalDelta(vital, (int)Math.Round(max * RestoreFraction));

        var vitalName = imbue == JewelryImbue.SecondWind ? "stamina" : "mana";
        player.Session.Network.EnqueueSend(
            new GameMessageSystemChat($"{GetName(imbue)} restores {restored} points of your {vitalName}.", ChatMessageType.Magic)
        );

        return restored > 0;
    }
}
