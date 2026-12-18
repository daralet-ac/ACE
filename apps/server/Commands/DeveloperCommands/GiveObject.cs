using ACE.Entity.Enum;
using ACE.Server.Commands.Handlers;
using ACE.Server.Network;

namespace ACE.Server.Commands.DeveloperCommands;

public class GiveObject
{
    [CommandHandler(
        "giveto",
        AccessLevel.Developer,
        CommandHandlerFlag.RequiresWorld,
        3,
        "Gives one of your items to an NPC or object, as if you dragged it onto them",
        "<item> to <target> [amount]: the item is a guid or a name of something you carry; "
            + "the target is a guid or a name of something you can see, nearest first, then your own items. "
            + "e.g. /giveto Stringy Meat to Campfire"
    )]
    public static void HandleGiveTo(Session session, params string[] parameters)
    {
        var text = string.Join(" ", parameters);
        var amount = 1;

        // an optional trailing number is the amount
        var lastSpace = text.LastIndexOf(' ');
        if (lastSpace > 0 && int.TryParse(text[(lastSpace + 1)..], out var parsed) && parsed > 0)
        {
            amount = parsed;
            text = text[..lastSpace];
        }

        if (!ItemLookup.TrySplit(text, "to", out var itemText, out var targetText))
        {
            CommandHandlerHelper.WriteOutputInfo(session, "Usage: /giveto <item> to <target> [amount]");
            return;
        }

        var item = ItemLookup.Find(session, itemText);
        if (item == null)
        {
            return;
        }

        var target = UseObject.Find(session.Player, targetText, out var problem, worldFirst: true);
        if (target == null)
        {
            CommandHandlerHelper.WriteOutputInfo(session, problem);
            return;
        }

        CommandHandlerHelper.WriteOutputInfo(
            session,
            $"Giving {amount} {ItemLookup.Describe(item)} to {ItemLookup.Describe(target)}."
        );
        session.Player.HandleActionGiveObjectRequest(target.Guid.Full, item.Guid.Full, amount);
    }
}
