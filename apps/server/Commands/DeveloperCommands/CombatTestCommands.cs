using System.Linq;
using ACE.Entity.Enum;
using ACE.Server.Commands.Handlers;
using ACE.Server.Network;
using ACE.Server.WorldObjects;

namespace ACE.Server.Commands.DeveloperCommands;

/// <summary>
/// Combat test commands: attack a target the way the client would, take off worn items, and salvage
/// </summary>
public class CombatTestCommands
{
    [CommandHandler(
        "attack",
        AccessLevel.Developer,
        CommandHandlerFlag.RequiresWorld,
        1,
        "Attacks a target with what you wield, as if you pressed the attack key: melee, missile, or a spell with a caster",
        "<target> [spell id]: the target is a guid or a name of something you can see, nearest first. "
            + "With a caster wielded, give the spell id to cast at it. e.g. /attack Olthoi Soldier, /attack 0x80002144 1"
    )]
    public static void HandleAttack(Session session, params string[] parameters)
    {
        var player = session.Player;
        uint spellId = 0;
        var nameParts = parameters;

        if (parameters.Length > 1 && uint.TryParse(parameters[^1], out var id))
        {
            spellId = id;
            nameParts = parameters[..^1];
        }

        var target = UseObject.Find(player, string.Join(" ", nameParts), out var problem, true);

        if (target == null)
        {
            CommandHandlerHelper.WriteOutputInfo(session, problem ?? "No target found.");
            return;
        }

        var wand = player.GetEquippedWand();
        var missile = player.GetEquippedMissileWeapon();
        var mode = wand != null ? CombatMode.Magic : missile != null ? CombatMode.Missile : CombatMode.Melee;

        if (mode == CombatMode.Magic && spellId == 0)
        {
            CommandHandlerHelper.WriteOutputInfo(session, "You wield a caster: give a spell id, e.g. /attack <target> 1");
            return;
        }

        void Attack()
        {
            switch (mode)
            {
                case CombatMode.Magic:
                    player.HandleActionCastTargetedSpell(target.Guid.Full, spellId);
                    break;
                case CombatMode.Missile:
                    player.HandleActionTargetedMissileAttack(target.Guid.Full, (uint)AttackHeight.Medium, 1.0f);
                    break;
                default:
                    player.HandleActionTargetedMeleeAttack(target.Guid.Full, (uint)AttackHeight.Medium, 1.0f);
                    break;
            }
        }

        CommandHandlerHelper.WriteOutputInfo(session, $"Attacking {ItemLookup.Describe(target)} ({mode}).");

        if (player.CombatMode == mode)
        {
            Attack();
        }
        else
        {
            player.HandleActionChangeCombatMode(mode, false, Attack);
        }
    }

    [CommandHandler(
        "unwield",
        AccessLevel.Developer,
        CommandHandlerFlag.RequiresWorld,
        1,
        "Takes off a worn or wielded item and puts it in your main pack",
        "<item>: a guid (0x80001490) or a name of something you wear"
    )]
    public static void HandleUnwield(Session session, params string[] parameters)
    {
        var item = ItemLookup.Find(session, string.Join(" ", parameters));

        if (item == null)
        {
            return;
        }

        if (item.CurrentWieldedLocation == null)
        {
            CommandHandlerHelper.WriteOutputInfo(session, $"{ItemLookup.Describe(item)} isn't worn.");
            return;
        }

        CommandHandlerHelper.WriteOutputInfo(session, $"Taking off {ItemLookup.Describe(item)}.");
        session.Player.HandleActionPutItemInContainer(item.Guid.Full, session.Player.Guid.Full);
    }

    [CommandHandler(
        "salvage",
        AccessLevel.Developer,
        CommandHandlerFlag.RequiresWorld,
        1,
        "Salvages an item with the Ust in your pack, as if you used the salvage window",
        "<item>: a guid (0x80001490) or a name of something in your pack"
    )]
    public static void HandleSalvage(Session session, params string[] parameters)
    {
        var item = ItemLookup.Find(session, string.Join(" ", parameters));

        if (item == null)
        {
            return;
        }

        var ust = session.Player.GetInventoryItemsOfWCID((uint)WeenieClassName.W_TINKERINGTOOL_CLASS).FirstOrDefault();

        if (ust == null)
        {
            CommandHandlerHelper.WriteOutputInfo(session, $"You need an Ust ({(uint)WeenieClassName.W_TINKERINGTOOL_CLASS}) in your pack.");
            return;
        }

        CommandHandlerHelper.WriteOutputInfo(session, $"Salvaging {ItemLookup.Describe(item)}.");
        session.Player.HandleSalvaging(ust.Guid.Full, [item.Guid.Full]);
    }
}
