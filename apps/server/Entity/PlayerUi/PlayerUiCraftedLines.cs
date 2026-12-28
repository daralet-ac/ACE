using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Entity.Enum.Properties;
using ACE.Server.Factories;
using ACE.Server.WorldObjects;

namespace ACE.Server.Entity.PlayerUi;

/// <summary>
/// What crafting has put on an item, as appraisal says it: the Market API's description (PlayerUiCorpseItem.Item) has
/// none of these.
/// </summary>
internal static class PlayerUiCraftedLines
{
    /// <summary>A line each, "name: what it does", or null when there's nothing, so the reply leaves it out.</summary>
    public static List<string> Of(WorldObject item)
    {
        var text = WeaponTreatment.GetAppraisalText(item) + ArmorTreatment.GetAppraisalProperty(item)?.Description
            + Infusion.GetAppraisalProperty(item)?.Description + OlthoiGear.GetAppraisalProperty(item)?.Description;

        var imbue = JewelryImbues.GetImbue(item);
        if (imbue != JewelryImbue.None)
        {
            text += $"{JewelryImbues.GetName(imbue)}: {JewelryImbues.GetDescription(imbue)}\n";
        }

        // as appraisal has it, for ammo that has shots of its craft left
        if (item is Ammunition { AmmoEffect: { } ammoEffect, AmmoEffectUsesRemaining: > 0 and var uses })
        {
            text += $"{(AmmoEffect)ammoEffect}: {uses:N0} uses left\n";
        }

        if (item.GadgetManaCost is { } gadgetManaCost)
        {
            text += $"Mana cost: {gadgetManaCost:N0} per use\n";
        }

        if (item is SigilTrinket)
        {
            if (item.GetProperty(PropertyInt.SigilTrinketPace) is { } pace)
            {
                text += $"Pace: {(SigilTrinketPaceType)pace}\n";
            }

            if (item.GetProperty(PropertyInt.SigilTrinketImbue) is > 0 and var trinketImbue)
            {
                text += $"Imbue: {(SigilTrinketImbue)trinketImbue}\n";
            }
        }

        // appraisal marks an armor treatment's line as a property description, "~ name: ..."
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.TrimStart('~', ' ')).ToList();
        return lines.Count > 0 ? lines : null;
    }
}
