using System.Collections.Generic;
using System.Linq;
using ACE.Entity.Enum;
using ACE.Server.Commands.Handlers;
using ACE.Server.Managers;
using ACE.Server.Network;

namespace ACE.Server.Commands.PlayerCommands;

/// <summary>
/// /endofbeta shows the account's progress on the Daralet End of Beta Event's three rewards (see EndOfBetaEvent)
/// </summary>
public class EndOfBetaCommand
{
    [CommandHandler(
        "endofbeta",
        AccessLevel.Player,
        CommandHandlerFlag.RequiresWorld,
        "Shows your account's progress toward the Daralet End of Beta Event rewards, and how to earn points.",
        ""
    )]
    public static void HandleEndOfBeta(Session session, params string[] parameters)
    {
        foreach (var line in Lines(session.Player.AccountQuests))
        {
            CommandHandlerHelper.WriteOutputInfo(session, line, ChatMessageType.Broadcast);
        }
    }

    public static List<string> Lines(AccountQuests quests)
    {
        int Points(EndOfBetaEvent.Track track) => EndOfBetaEvent.GetPoints(quests, track);

        // e.g. "12/50 (10 unlocked)", "100/100 (10, 50, 100 unlocked)" or "4/10"
        string Progress(string reward)
        {
            var points = EndOfBetaEvent.RewardPoints(reward, Points);
            var unlocked = EndOfBetaEvent.Tiers.Where(t => EndOfBetaEvent.IsUnlocked(quests, reward, t)).ToList();

            return EndOfBetaEvent.Progress(points) + (unlocked.Count > 0 ? $" ({string.Join(", ", unlocked)} unlocked)" : "");
        }

        var lines = new List<string>
        {
            EndOfBetaEvent.IsActive
                ? "The Daralet End of Beta Event is on! Your points count for your whole account, and each track has rewards at 10, 50 and 100 points."
                : "The Daralet End of Beta Event is not on right now. Points can only be earned while they are; rewards you've unlocked are kept.",
            $"Login: {(EndOfBetaEvent.HasLoginReward(quests) ? "unlocked" : "log in while the event is on")}",
            $"Arena: {Progress(EndOfBetaEvent.ArenaReward)} - 3 for a 3v3 match, 2 for a 2v2, 1 for a 1v1, 1 for watching a match to its end.",
            $"Capstone: {Progress(EndOfBetaEvent.CapstoneReward)} - 3 for a capstone finished with 3 or more players, 2 with 2, 1 alone.",
            $"Market: {Progress(EndOfBetaEvent.MarketReward)} - listings sold or expired {Points(EndOfBetaEvent.Track.MarketListings)}/{EndOfBetaEvent.MarketPointsCap} ({EndOfBetaEvent.GetPendingListings(quests)} pending), purchases {Points(EndOfBetaEvent.Track.MarketPurchases)}/{EndOfBetaEvent.MarketPointsCap}. A listing's point is pending until it sells or expires, and cancelling it takes the point away. Each item earns once, only listings of {EndOfBetaEvent.MarketMinimumPrice:N0} pyreals or more count, and buying from yourself doesn't.",
        };

        return lines;
    }
}
