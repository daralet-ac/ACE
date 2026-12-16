using ACE.Entity.Enum;
using ACE.Server.Commands.Handlers;
using ACE.Server.Network;

namespace ACE.Server.Commands.DeveloperCommands;

public class UseObjectWith
{
    [CommandHandler(
        "usewith",
        AccessLevel.Developer,
        CommandHandlerFlag.RequiresWorld,
        1,
        "Uses one item on another, as if you double-clicked the first and clicked the second",
        "<item> on <target>, or <guid> to use it on the last appraised object\n"
            + "Items are a guid (0x80001490) or a name of something you carry, e.g. /usewith Tanning Kit on Tattered Beast Hide"
    )]
    public static void HandleUseWithTarget(Session session, params string[] parameters)
    {
        var text = string.Join(" ", parameters);

        if (ItemLookup.TrySplit(text, "on", out var sourceText, out var targetText))
        {
            var source = ItemLookup.Find(session, sourceText);
            if (source == null)
            {
                return;
            }

            var target = ItemLookup.Find(session, targetText);
            if (target == null)
            {
                return;
            }

            CommandHandlerHelper.WriteOutputInfo(
                session,
                $"Using {ItemLookup.Describe(source)} on {ItemLookup.Describe(target)}."
            );
            session.Player.HandleActionUseWithTarget(source.Guid.Full, target.Guid.Full);
            return;
        }

        if (!ItemLookup.TryParseGuid(parameters[0], out var guid))
        {
            CommandHandlerHelper.WriteOutputInfo(session, $"Invalid guid {parameters[0]}. To use an item by name: /usewith <item> on <target>");
            return;
        }

        var lastAppraised = CommandHandlerHelper.GetLastAppraisedObject(session);

        if (lastAppraised == null)
        {
            return;
        }

        session.Player.HandleActionUseWithTarget(guid, lastAppraised.Guid.Full);
    }
}
