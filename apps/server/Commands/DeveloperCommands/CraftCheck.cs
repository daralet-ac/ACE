using System;
using System.Linq;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Server.Commands.Handlers;
using ACE.Server.Network;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.WorldObjects;
using Serilog;

namespace ACE.Server.Commands.DeveloperCommands;

public class CraftCheck
{
    private static readonly ILogger _log = Log.ForContext<CraftCheck>();

    /// <summary>
    /// Shows what the unique profession crafts on your gear add up to, in chat and in the server log
    /// </summary>
    [CommandHandler(
        "craftcheck",
        AccessLevel.Developer,
        CommandHandlerFlag.RequiresWorld,
        "Shows the totals of the profession crafts on your worn gear and wielded weapon",
        "craftcheck"
    )]
    public static void HandleCraftCheck(Session session, params string[] parameters)
    {
        var player = session.Player;
        var weapon = player.GetEquippedWeapon() ?? player.GetEquippedWand();
        var (treatment, secondsLeft) = WeaponTreatment.GetActiveTreatment(weapon);
        var ammo = WeaponTreatment.GetAmmoEffect(player);

        var worn = string.Join(
            ", ",
            Enum.GetValues<ArmorTreatmentKind>()
                .Select(k => (k, n: ArmorTreatment.CountWorn(player, k)))
                .Where(x => x.n > 0)
                .Select(x => $"{x.k} x{x.n}")
        );

        var text =
            $"Deception {player.GetCreatureSkill(Skill.Deception).Current}, DamageRating {player.GetDamageRating()}, "
            + $"CritDamageResistRating {player.GetCritDamageResistRating()}, SpellweaveManaMod {ArmorPatch.GetSpellweaveManaCostMod(player):0.###}; "
            + $"worn treatments [{worn}]; "
            + $"weapon {weapon?.Name ?? "none"}: treatment {treatment?.ToString() ?? "none"} ({Math.Round(secondsLeft)}s), "
            + $"modification {WeaponTreatment.GetModification(weapon)?.ToString() ?? "none"}, "
            + $"attuned {weapon?.GetProperty(PropertyInt.CraftAttunedCreatureType)?.ToString() ?? "none"}, "
            + $"damage mod {WeaponTreatment.GetPhysicalDamageMod(weapon):0.###}, speed mod {WeaponTreatment.GetAttackSpeedMod(weapon):0.###}, "
            + $"armor pen {WeaponTreatment.GetArmorPenetration(weapon):0.###}, crit +{WeaponTreatment.GetCritChanceBonus(weapon):0.###}, "
            + $"spell crit +{WeaponTreatment.GetSpellCritChanceBonus(weapon):0.###}, proc x{WeaponTreatment.GetProcChanceMod(weapon):0.###}; "
            + $"ammo effect {ammo?.ToString() ?? "none"}";

        session.Network.EnqueueSend(new GameMessageSystemChat(text, ChatMessageType.Broadcast));
        _log.Information("[CRAFTCHECK] {Player}: {Text}", player.Name, text);
    }
}
