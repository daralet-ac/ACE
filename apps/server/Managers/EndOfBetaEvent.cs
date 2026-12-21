using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Common;
using ACE.Database.Models.Shard;
using ACE.Entity.Enum;
using ACE.Server.WorldObjects;
using Serilog;

namespace ACE.Server.Managers;

/// <summary>
/// The Daralet End of Beta Event: while the world event EventName is on, playing the arena, running capstones and trading on the
/// market earn account-wide points on three tracks, and each track unlocks rewards for the whole account at 10, 50 and
/// 100 points (Tiers).
///
/// Points and unlocks are ACCOUNT_ quests (AccountQuestManager), so content and /style can check the unlocks like any
/// other quest flag, and an unlock is kept when the event ends. A point's count is its quest's NumTimesCompleted.
///
/// Arena: 3/2/1 for finishing a 3v3/2v2/1v1 match, win, lose or draw, and 1 for watching a match to its end.
/// Capstone: 3/2/1 for a run finished by 3+/2/1 accounts (the capstone leaderboard's runs, CapstoneRunTracker).
/// Market: 1 per item listed for 5,000 pyreals or more, pending until it sells or expires and lost if it is cancelled
/// (seller, up to 50, each item once), and 1 per such listing bought (buyer, up to 50). Buying from your own account
/// earns neither.
///
/// Each account earns once per match or run, however many of its characters were in it.
/// </summary>
public static class EndOfBetaEvent
{
    private static readonly ILogger _log = Log.ForContext(typeof(EndOfBetaEvent));

    /// <summary>
    /// The world event (the event table) that turns point earning on and off
    /// </summary>
    public const string EventName = "DaraletEndOfBetaEvent";

    public const string QuestPrefix = AccountQuestManager.Prefix + "EndOfBeta";

    /// <summary>
    /// The points at which each track unlocks a reward, lowest first. The last is the track's top reward.
    /// </summary>
    public static readonly int[] Tiers = [10, 50, 100];

    public static int TopTier => Tiers[^1];

    /// <summary>
    /// The most points each market track (listings, purchases) can hold: together they reach the top tier
    /// </summary>
    public const int MarketPointsCap = 50;

    /// <summary>
    /// The least a listing can be priced at, in pyreals, to count for market points
    /// </summary>
    public const int MarketMinimumPrice = 5000;

    public enum Track
    {
        Arena,
        Capstone,
        MarketListings,
        MarketPurchases,
    }

    public static string PointsQuest(Track track) => $"{QuestPrefix}{track}Points";

    /// <summary>
    /// The flag a track's reward tier checks: ACCOUNT_Beta&lt;Arena|Capstone|Market&gt;&lt;10|50|100&gt;, e.g.
    /// ACCOUNT_BetaArena10. The market's two point tracks share one set of unlocks. Content (/style ItemStyles) already
    /// checks ACCOUNT_BetaArena10 and ACCOUNT_BetaCapstone10.
    /// </summary>
    public static string UnlockQuest(string reward, int tier) => $"{AccountQuestManager.Prefix}Beta{reward}{tier}";

    /// <summary>
    /// The lowest tier the points haven't reached, or null once every tier is reached
    /// </summary>
    public static int? NextTier(int points) => Tiers.Where(t => points < t).Cast<int?>().FirstOrDefault();

    /// <summary>
    /// Points toward the next tier, e.g. "12/50", or "100/100" once every tier is reached
    /// </summary>
    public static string Progress(int points)
    {
        var next = NextTier(points);
        return next.HasValue ? $"{points}/{next}" : $"{Math.Min(points, TopTier)}/{TopTier}";
    }

    public const string ArenaReward = "Arena";
    public const string CapstoneReward = "Capstone";
    public const string MarketReward = "Market";

    public static bool IsActive => EventManager.IsEventStarted(EventName, null, null);

    /// <summary>
    /// 3 for a 3v3 (or bigger), 2 for a 2v2, 1 for a 1v1
    /// </summary>
    public static int ArenaMatchPoints(int fightersPerSide) => Math.Clamp(fightersPerSide, 1, 3);

    /// <summary>
    /// 3 for 3 or more accounts, 2 for 2, 1 for 1
    /// </summary>
    public static int CapstonePoints(int accounts) => Math.Clamp(accounts, 1, 3);

    public const int ArenaSpectatePoints = 1;

    /// <summary>
    /// Whether a listing counts for market points: priced at MarketMinimumPrice or more
    /// </summary>
    public static bool ListingCounts(PlayerMarketListing listing) =>
        listing != null && listing.ListedPrice >= MarketMinimumPrice;

    /// <summary>
    /// The points a track has after adding some: never past the track's cap
    /// </summary>
    public static int AddPoints(Track track, int current, int added)
    {
        var total = Math.Max(0, current) + Math.Max(0, added);
        var cap = Cap(track);

        return cap.HasValue ? Math.Min(total, cap.Value) : total;
    }

    public static int? Cap(Track track) =>
        track is Track.MarketListings or Track.MarketPurchases ? MarketPointsCap : null;

    /// <summary>
    /// A track's points toward its reward: the market's reward counts its listing and purchase points together
    /// </summary>
    public static int RewardPoints(string reward, Func<Track, int> points)
    {
        return reward switch
        {
            ArenaReward => points(Track.Arena),
            CapstoneReward => points(Track.Capstone),
            MarketReward => points(Track.MarketListings) + points(Track.MarketPurchases),
            _ => 0,
        };
    }

    public static string RewardOf(Track track) =>
        track switch
        {
            Track.Arena => ArenaReward,
            Track.Capstone => CapstoneReward,
            _ => MarketReward,
        };

    private static readonly object awardLock = new();

    public static int GetPoints(AccountQuests quests, Track track)
    {
        return quests?.GetQuest(PointsQuest(track))?.NumTimesCompleted ?? 0;
    }

    public static bool IsUnlocked(AccountQuests quests, string reward, int tier)
    {
        return quests?.GetQuest(UnlockQuest(reward, tier)) != null;
    }

    /// <summary>
    /// Adds points to an account's track if the event is on, stamping its reward's unlock once it has enough, and tells
    /// the account's online characters. The account doesn't need to be online.
    /// </summary>
    public static void Award(uint accountId, Track track, int points, string reason)
    {
        if (points <= 0 || accountId == 0 || !IsActive)
        {
            return;
        }

        try
        {
            AwardNow(accountId, track, points, reason);
        }
        catch (Exception ex)
        {
            // the event should never break the arena, a capstone or a market sale
            _log.Error(ex, "[END OF BETA] Couldn't award {Points} {Track} points to account {AccountId}", points, track, accountId);
        }
    }

    private static void AwardNow(uint accountId, Track track, int points, string reason)
    {
        var quests = AccountQuestManager.Get(accountId);
        var reward = RewardOf(track);

        int before;
        int after;
        int rewardPoints;
        var unlockedNow = new List<int>();

        lock (awardLock)
        {
            before = GetPoints(quests, track);
            after = AddPoints(track, before, points);

            if (after == before)
            {
                return;
            }

            var now = (uint)Time.GetUnixTime();

            var entry = quests.GetOrCreateQuest(PointsQuest(track), out _);
            entry.NumTimesCompleted = after;
            entry.LastTimeCompleted = now;
            quests.Save(entry);

            rewardPoints = RewardPoints(reward, t => GetPoints(quests, t));

            // every tier reached, not only the newest, so a tier missed earlier (or added later) is caught up
            foreach (var tier in Tiers.Where(t => rewardPoints >= t && !IsUnlocked(quests, reward, t)).ToList())
            {
                var unlock = quests.GetOrCreateQuest(UnlockQuest(reward, tier), out _);
                unlock.NumTimesCompleted = 1;
                unlock.LastTimeCompleted = now;
                quests.Save(unlock);
                unlockedNow.Add(tier);
            }
        }

        _log.Information(
            "[END OF BETA] Account {AccountId}: +{Points} {Track} ({Reason}), {RewardPoints}/{Top} {Reward}{Unlocked}",
            accountId,
            after - before,
            track,
            reason,
            rewardPoints,
            TopTier,
            reward,
            unlockedNow.Count > 0 ? $" - unlocked {string.Join(", ", unlockedNow)}" : ""
        );

        var messages = new List<string>
        {
            $"[End of Beta] {reason}: +{after - before} {Describe(track)} point{(after - before == 1 ? "" : "s")} ({Progress(rewardPoints)} {reward}).",
        };

        messages.AddRange(
            unlockedNow.Select(tier => $"[End of Beta] You have earned the {tier}-point {reward} End of Beta reward for your whole account!")
        );

        foreach (var player in OnlineCharacters(accountId))
        {
            foreach (var message in messages)
            {
                player.SendMessage(message, ChatMessageType.Broadcast);
            }
        }
    }

    private static string Describe(Track track) =>
        track switch
        {
            Track.Arena => "arena",
            Track.Capstone => "capstone",
            Track.MarketListings => "market listing",
            _ => "market purchase",
        };

    private static IEnumerable<Player> OnlineCharacters(uint accountId)
    {
        return PlayerManager.GetAllOnline().Where(p => p.Account?.AccountId == accountId && p.Session != null);
    }

    /// <summary>
    /// Awards each account once: the most points any of its characters earned, so an account fighting with one character
    /// and watching with another gets the fight's points
    /// </summary>
    public static Dictionary<uint, int> OncePerAccount(IEnumerable<(uint AccountId, int Points)> earned)
    {
        var byAccount = new Dictionary<uint, int>();

        foreach (var (accountId, points) in earned)
        {
            if (accountId == 0)
            {
                continue;
            }

            if (!byAccount.TryGetValue(accountId, out var best) || points > best)
            {
                byAccount[accountId] = points;
            }
        }

        return byAccount;
    }

    private static uint AccountOf(uint characterGuid)
    {
        return PlayerManager.FindByGuid(characterGuid)?.Account?.AccountId ?? 0;
    }

    // ---- logging in ----

    /// <summary>
    /// The lone reward for logging in while the event is on: one flag, no points
    /// </summary>
    public const string LoginReward = "Login";

    /// <summary>
    /// ACCOUNT_BetaLogin: stamped on an account the first time one of its characters is in the world while the event is on
    /// </summary>
    public static string LoginQuest => $"{AccountQuestManager.Prefix}Beta{LoginReward}";

    public static bool HasLoginReward(AccountQuests quests) => quests?.GetQuest(LoginQuest) != null;

    /// <summary>
    /// A character entered the world: during the event, its account earns the login reward
    /// </summary>
    public static void OnPlayerEnteredWorld(Player player)
    {
        if (!IsActive || player == null)
        {
            return;
        }

        // told a few seconds in, so the message isn't lost among the login messages
        var chain = new ACE.Server.Entity.Actions.ActionChain();
        chain.AddDelaySeconds(5.0f);
        chain.AddAction(player, () => GiveLoginReward(player));
        chain.EnqueueChain();
    }

    /// <summary>
    /// The event was started: everyone already in the world earns the login reward
    /// </summary>
    public static void OnEventStarted()
    {
        foreach (var player in PlayerManager.GetAllOnline().Where(p => p.Session != null))
        {
            GiveLoginReward(player);
        }
    }

    private static void GiveLoginReward(Player player)
    {
        try
        {
            var accountId = player.Account?.AccountId ?? 0;

            if (accountId == 0 || !IsActive)
            {
                return;
            }

            var quests = AccountQuestManager.Get(accountId);

            lock (awardLock)
            {
                if (HasLoginReward(quests))
                {
                    return;
                }

                var entry = quests.GetOrCreateQuest(LoginQuest, out _);
                entry.NumTimesCompleted = 1;
                entry.LastTimeCompleted = (uint)Time.GetUnixTime();
                quests.Save(entry);
            }

            _log.Information("[END OF BETA] Account {AccountId}: login reward", accountId);

            foreach (var online in OnlineCharacters(accountId))
            {
                online.SendMessage(
                    "[End of Beta] Welcome to the Daralet End of Beta Event! Logging in has earned your whole account a cloak style. Type /endofbeta to see how to earn more.",
                    ChatMessageType.Broadcast
                );
            }
        }
        catch (Exception ex)
        {
            _log.Error(ex, "[END OF BETA] Couldn't give the login reward to {Player}", player?.Name);
        }
    }

    // ---- hooks ----

    /// <summary>
    /// An arena match has ended (ArenaManager.Finish): its fighters and the spectators who watched it to the end
    /// </summary>
    public static void OnArenaMatchFinished(IReadOnlyCollection<(uint Guid, int Side)> fighters, IEnumerable<uint> spectators)
    {
        if (!IsActive || fighters == null || fighters.Count == 0)
        {
            return;
        }

        var sides = fighters.Select(f => f.Side).Distinct().Count();
        var perSide = sides == 0 ? fighters.Count : (int)Math.Ceiling(fighters.Count / (double)sides);
        var matchPoints = ArenaMatchPoints(perSide);
        var reason = $"{perSide}v{perSide} arena match";

        var fighterAccounts = fighters.Select(f => AccountOf(f.Guid)).ToHashSet();

        var earned = fighterAccounts
            .Select(a => (a, matchPoints))
            .Concat((spectators ?? []).Select(s => (AccountOf(s), ArenaSpectatePoints)));

        foreach (var (accountId, points) in OncePerAccount(earned))
        {
            Award(accountId, Track.Arena, points, fighterAccounts.Contains(accountId) ? reason : "Watched an arena match");
        }
    }

    /// <summary>
    /// A capstone run was recorded (CapstoneRunTracker): its roster's characters
    /// </summary>
    public static void OnCapstoneCompleted(string dungeon, IEnumerable<uint> roster)
    {
        if (!IsActive || roster == null)
        {
            return;
        }

        var accounts = roster.Select(AccountOf).Where(a => a != 0).Distinct().ToList();

        if (accounts.Count == 0)
        {
            return;
        }

        var points = CapstonePoints(accounts.Count);

        foreach (var accountId in accounts)
        {
            Award(accountId, Track.Capstone, points, $"Completed {dungeon}");
        }
    }

    // ---- market listings ----
    //
    // A listing point is pending from when the item is listed (during the event, at MarketMinimumPrice or more) until the
    // listing sells or expires, which makes it a point; cancelling it takes the pending point away. Each item (by its
    // biota) earns a listing point once: the flag ACCOUNT_EndOfBetaListedItem<biota id> is kept once its point is earned, so
    // relisting an item that expired earns nothing. Pending and earned points together can't pass MarketPointsCap, so a
    // full track can still be listed into once a pending listing is cancelled.

    public const string ListedItemPrefix = QuestPrefix + "ListedItem";

    public const int ListedItemPending = 1;
    public const int ListedItemEarned = 2;

    public static string ListedItemQuest(uint itemBiotaId) => ListedItemPrefix + itemBiotaId;

    /// <summary>
    /// The account's listed items whose point is still pending
    /// </summary>
    public static int GetPendingListings(AccountQuests quests)
    {
        return quests?.GetQuests()
                .Count(q =>
                    q.QuestName.StartsWith(ListedItemPrefix, StringComparison.OrdinalIgnoreCase)
                    && q.NumTimesCompleted == ListedItemPending
                ) ?? 0;
    }

    /// <summary>
    /// What listing an item does now: Pending (it earns a pending point), or why it doesn't
    /// </summary>
    public enum ListingResult
    {
        Pending,
        NotCounted,
        AlreadyCounted,
        TrackFull,
    }

    public static ListingResult CheckListing(int? itemFlag, int earned, int pending, bool counts)
    {
        if (!counts)
        {
            return ListingResult.NotCounted;
        }

        if (itemFlag.HasValue)
        {
            return ListingResult.AlreadyCounted;
        }

        if (earned + pending >= MarketPointsCap)
        {
            return ListingResult.TrackFull;
        }

        return ListingResult.Pending;
    }

    /// <summary>
    /// A market listing was created: its item's listing point is pending, if it counts
    /// </summary>
    public static void OnListingCreated(Player seller, PlayerMarketListing listing)
    {
        if (!IsActive || seller == null || listing == null || listing.ItemBiotaId == 0)
        {
            return;
        }

        try
        {
            var quests = AccountQuestManager.Get(listing.SellerAccountId);
            ListingResult result;
            int pending;

            lock (awardLock)
            {
                var flag = quests.GetQuest(ListedItemQuest(listing.ItemBiotaId))?.NumTimesCompleted;
                pending = GetPendingListings(quests);

                result = CheckListing(flag, GetPoints(quests, Track.MarketListings), pending, ListingCounts(listing));

                if (result == ListingResult.Pending)
                {
                    var entry = quests.GetOrCreateQuest(ListedItemQuest(listing.ItemBiotaId), out _);
                    entry.NumTimesCompleted = ListedItemPending;
                    entry.LastTimeCompleted = (uint)Time.GetUnixTime();
                    quests.Save(entry);
                    pending++;
                }
            }

            var message = result switch
            {
                ListingResult.Pending =>
                    $"[End of Beta] Market listing: +1 pending market listing point, earned when it sells or expires ({pending} pending). Cancelling it takes the point away.",
                ListingResult.NotCounted =>
                    $"[End of Beta] Only listings of {MarketMinimumPrice:N0} pyreals or more earn market listing points.",
                ListingResult.AlreadyCounted => "[End of Beta] This item has already earned a market listing point.",
                _ => $"[End of Beta] You already have {MarketPointsCap} market listing points earned or pending.",
            };

            seller.SendMessage(message, ChatMessageType.Broadcast);
        }
        catch (Exception ex)
        {
            _log.Error(ex, "[END OF BETA] Couldn't track market listing {ListingId}", listing.Id);
        }
    }

    /// <summary>
    /// Ends a listing's pending point: earned makes it a point (it sold or expired), otherwise it is taken away (cancelled,
    /// or bought by its own account). Does nothing for a listing that has no pending point. Works after the event is over,
    /// for a listing listed while it was on.
    /// </summary>
    private static void ResolveListing(PlayerMarketListing listing, bool earned, string reason)
    {
        if (listing == null || listing.ItemBiotaId == 0)
        {
            return;
        }

        try
        {
            var quests = AccountQuestManager.Get(listing.SellerAccountId);
            var questName = ListedItemQuest(listing.ItemBiotaId);

            lock (awardLock)
            {
                var entry = quests.GetQuest(questName);

                if (entry == null || entry.NumTimesCompleted != ListedItemPending)
                {
                    return;
                }

                if (!earned)
                {
                    quests.EraseQuest(questName);
                }
                else
                {
                    entry.NumTimesCompleted = ListedItemEarned;
                    entry.LastTimeCompleted = (uint)Time.GetUnixTime();
                    quests.Save(entry);
                }
            }

            if (earned)
            {
                AwardNow(listing.SellerAccountId, Track.MarketListings, 1, reason);
            }
            else
            {
                foreach (var player in OnlineCharacters(listing.SellerAccountId))
                {
                    player.SendMessage($"[End of Beta] {reason}: its pending market listing point is gone.", ChatMessageType.Broadcast);
                }
            }
        }
        catch (Exception ex)
        {
            _log.Error(ex, "[END OF BETA] Couldn't resolve market listing {ListingId}", listing.Id);
        }
    }

    /// <summary>
    /// A market listing sold: its pending listing point is earned, and the buyer gets a purchase point if it counts. A
    /// listing bought by its own account earns neither, and loses its pending point.
    /// </summary>
    public static void OnListingSold(PlayerMarketListing listing, uint buyerAccountId)
    {
        if (listing == null)
        {
            return;
        }

        if (listing.SellerAccountId == buyerAccountId)
        {
            ResolveListing(listing, earned: false, "You bought your own market listing");
            return;
        }

        ResolveListing(listing, earned: true, "Market listing sold");

        if (ListingCounts(listing))
        {
            Award(buyerAccountId, Track.MarketPurchases, 1, "Market purchase");
        }
    }

    /// <summary>
    /// An expired market listing's item went back to its seller: its pending point is earned
    /// </summary>
    public static void OnListingExpired(PlayerMarketListing listing)
    {
        ResolveListing(listing, earned: true, "Market listing expired");
    }

    /// <summary>
    /// An expired listing's item couldn't be given back by the claim (it is missing, or already out of escrow): its
    /// pending point is taken away, so it doesn't stay pending, holding a place under the cap, forever
    /// </summary>
    public static void OnListingNotReturned(PlayerMarketListing listing)
    {
        ResolveListing(listing, earned: false, "A market listing's item couldn't be returned");
    }

    /// <summary>
    /// A market listing was cancelled: its pending point is taken away
    /// </summary>
    public static void OnListingCancelled(PlayerMarketListing listing)
    {
        ResolveListing(listing, earned: false, "Market listing cancelled");
    }
}
