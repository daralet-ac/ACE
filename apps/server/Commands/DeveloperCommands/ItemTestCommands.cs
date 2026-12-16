using System.Linq;
using ACE.Entity.Enum;
using ACE.Server.Commands.Handlers;
using ACE.Server.Network;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.Commands.DeveloperCommands;

/// <summary>
/// Chat versions of the inventory clicks, for testing items without the client's mouse:
/// answer a yes/no question, wield an item, merge two stacks, and appraise an item.
/// </summary>
public class ItemTestCommands
{
    [CommandHandler(
        "confirm",
        AccessLevel.Developer,
        CommandHandlerFlag.RequiresWorld,
        1,
        "Answers your open yes/no questions, as if you clicked the button",
        "yes | no"
    )]
    public static void HandleConfirm(Session session, params string[] parameters)
    {
        bool response;

        switch (parameters[0].ToLowerInvariant())
        {
            case "yes":
            case "y":
                response = true;
                break;

            case "no":
            case "n":
                response = false;
                break;

            default:
                CommandHandlerHelper.WriteOutputInfo(session, "Usage: /confirm yes or /confirm no");
                return;
        }

        var answered = session.Player.ConfirmationManager.AnswerAll(response);

        if (answered.Count == 0)
        {
            CommandHandlerHelper.WriteOutputInfo(session, "You have no open question to answer.");
            return;
        }

        CommandHandlerHelper.WriteOutputInfo(
            session,
            $"Answered {(response ? "yes" : "no")} to: {string.Join(", ", answered)}."
        );
    }

    [CommandHandler(
        "wield",
        AccessLevel.Developer,
        CommandHandlerFlag.RequiresWorld,
        1,
        "Wields or wears one of your items, as if you dragged it onto your paperdoll",
        "<item>: a guid (0x80001490) or a name of something you carry"
    )]
    public static void HandleWield(Session session, params string[] parameters)
    {
        var item = ItemLookup.Find(session, string.Join(" ", parameters));

        if (item == null)
        {
            return;
        }

        var location = item.ValidLocations ?? EquipMask.None;

        if (location == EquipMask.None)
        {
            CommandHandlerHelper.WriteOutputInfo(session, $"{ItemLookup.Describe(item)} can't be wielded.");
            return;
        }

        CommandHandlerHelper.WriteOutputInfo(session, $"Wielding {ItemLookup.Describe(item)} ({location}).");
        session.Player.HandleActionGetAndWieldItem(item.Guid.Full, location);
    }

    [CommandHandler(
        "merge",
        AccessLevel.Developer,
        CommandHandlerFlag.RequiresWorld,
        3,
        "Merges a whole stack into another, as if you dragged one onto the other",
        "<stack> into <stack>: each a guid (0x80001490) or a name of something you carry"
    )]
    public static void HandleMerge(Session session, params string[] parameters)
    {
        if (!ItemLookup.TrySplit(string.Join(" ", parameters), "into", out var fromText, out var toText))
        {
            CommandHandlerHelper.WriteOutputInfo(session, "Usage: /merge <stack> into <stack>");
            return;
        }

        var from = ItemLookup.Find(session, fromText);
        if (from == null)
        {
            return;
        }

        var to = ItemLookup.Find(session, toText);
        if (to == null)
        {
            return;
        }

        if (from == to)
        {
            CommandHandlerHelper.WriteOutputInfo(session, "Those are the same stack. Use guids to pick two stacks with the same name.");
            return;
        }

        if ((from.MaxStackSize ?? 1) <= 1 || from.WeenieClassId != to.WeenieClassId)
        {
            CommandHandlerHelper.WriteOutputInfo(
                session,
                $"{ItemLookup.Describe(from)} can't merge into {ItemLookup.Describe(to)}: only stacks of the same stackable item merge."
            );
            return;
        }

        var amount = from.StackSize ?? 1;

        CommandHandlerHelper.WriteOutputInfo(
            session,
            $"Merging {amount} from {ItemLookup.Describe(from)} into {ItemLookup.Describe(to)}."
        );
        session.Player.HandleActionStackableMerge(from.Guid.Full, to.Guid.Full, amount);
    }

    [CommandHandler(
        "examine",
        AccessLevel.Developer,
        CommandHandlerFlag.RequiresWorld,
        1,
        "Appraises one of your items, as if you selected it. It becomes the target of /setproperty and /propertydump",
        "<item>: a guid (0x80001490) or a name of something you carry"
    )]
    public static void HandleExamine(Session session, params string[] parameters)
    {
        var item = ItemLookup.Find(session, string.Join(" ", parameters));

        if (item == null)
        {
            return;
        }

        CommandHandlerHelper.WriteOutputInfo(session, $"Appraising {ItemLookup.Describe(item)}.");
        session.Player.HandleActionIdentifyObject(item.Guid.Full);
    }

    /// <summary>
    /// Lists your items whose names match, with their guids, so two items with the same name can be told apart.
    /// </summary>
    [CommandHandler(
        "finditem",
        AccessLevel.Developer,
        CommandHandlerFlag.RequiresWorld,
        1,
        "Lists your items whose names match, with their guids and stack sizes",
        "<name>"
    )]
    public static void HandleFindItem(Session session, params string[] parameters)
    {
        var text = string.Join(" ", parameters);
        var possessions = session.Player.GetAllPossessions();
        var matches = ItemLookup.MatchNames(possessions.Select(p => p.Name).ToList(), text);

        if (matches.Count == 0)
        {
            CommandHandlerHelper.WriteOutputInfo(session, $"You have nothing named \"{text}\".");
            return;
        }

        var lines = matches.Select(i =>
        {
            var item = possessions[i];
            var stack = item.StackSize is > 1 ? $" x{item.StackSize}" : "";
            var wielded = item.CurrentWieldedLocation != null ? " (wielded)" : "";
            return $"{ItemLookup.Describe(item)}{stack}{wielded}";
        });

        session.Network.EnqueueSend(
            new GameMessageSystemChat($"{matches.Count} match \"{text}\":\n{string.Join("\n", lines)}", ChatMessageType.System)
        );
    }
}
