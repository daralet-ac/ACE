using System.Collections.Generic;
using System.Linq;
using ACE.Entity.Enum;
using ACE.Server.Commands.Handlers;
using ACE.Server.Network;
using ACE.Server.WorldObjects;

namespace ACE.Server.Commands.DeveloperCommands;

public class UseObject
{
    [CommandHandler(
        "use",
        AccessLevel.Developer,
        CommandHandlerFlag.RequiresWorld,
        0,
        "Uses an object, as if you double-clicked it: talks to an NPC, opens a book, uses a gem",
        "[object], or nothing to use the last appraised object\n"
            + "The object is a guid, or a name: your own items first, then what you can see, nearest first. "
            + "e.g. /use Mei, /use Armorsmithing Gem of Forgetfulness"
    )]
    public static void HandleUse(Session session, params string[] parameters)
    {
        var target =
            parameters.Length == 0
                ? CommandHandlerHelper.GetLastAppraisedObject(session)
                : Find(session.Player, string.Join(" ", parameters), out var problem)
                    ?? Report(session, problem);

        if (target == null)
        {
            return;
        }

        CommandHandlerHelper.WriteOutputInfo(session, $"Using {ItemLookup.Describe(target)}.");
        session.Player.HandleActionUseItem(target.Guid.Full);
    }

    private static WorldObject Report(Session session, string problem)
    {
        CommandHandlerHelper.WriteOutputInfo(session, problem);
        return null;
    }

    /// <summary>
    /// A guid anywhere the player can reach or see, or a name among the player's items and then the objects they can see.
    /// With worldFirst, names are looked up among the objects they can see first (a target to give to).
    /// </summary>
    internal static WorldObject Find(Player player, string text, out string problem, bool worldFirst = false)
    {
        problem = null;
        var visible = player
            .PhysicsObj.ObjMaint.GetVisibleObjectsValues()
            .Select(p => p.WeenieObj?.WorldObject)
            .Where(wo => wo != null && wo != player)
            .OrderBy(wo => player.GetDistance(wo))
            .ToList();

        if (ItemLookup.TryParseGuid(text, out var guid))
        {
            var byGuid =
                player.FindObject(guid, Player.SearchLocations.Everywhere, out _, out _, out _)
                ?? visible.FirstOrDefault(wo => wo.Guid.Full == guid);

            if (byGuid == null)
            {
                problem = $"Nothing found with guid 0x{guid:X8}.";
            }

            return byGuid;
        }

        var searchOrder = worldFirst
            ? new List<List<WorldObject>> { visible, player.GetAllPossessions() }
            : new List<List<WorldObject>> { player.GetAllPossessions(), visible };

        foreach (var candidates in searchOrder)
        {
            var matches = ItemLookup.MatchNames(candidates.Select(c => c.Name).ToList(), text);

            if (matches.Count > 0)
            {
                return candidates[matches[0]];
            }
        }

        problem = $"Nothing you carry or can see is named \"{text}\".";
        return null;
    }
}
