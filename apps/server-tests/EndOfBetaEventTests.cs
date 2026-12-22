using System.Linq;
using ACE.Database.Models.Shard;
using ACE.Server.Commands.PlayerCommands;
using ACE.Server.Managers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class EndOfBetaEventTests
{
    [TestMethod]
    public void ArenaMatchPoints_AreThreeTwoOneBySize()
    {
        Assert.AreEqual(1, EndOfBetaEvent.ArenaMatchPoints(1));
        Assert.AreEqual(2, EndOfBetaEvent.ArenaMatchPoints(2));
        Assert.AreEqual(3, EndOfBetaEvent.ArenaMatchPoints(3));
        Assert.AreEqual(3, EndOfBetaEvent.ArenaMatchPoints(5));
    }

    [TestMethod]
    public void CapstonePoints_AreThreeForThreeOrMoreAccounts()
    {
        Assert.AreEqual(1, EndOfBetaEvent.CapstonePoints(1));
        Assert.AreEqual(2, EndOfBetaEvent.CapstonePoints(2));
        Assert.AreEqual(3, EndOfBetaEvent.CapstonePoints(3));
        Assert.AreEqual(3, EndOfBetaEvent.CapstonePoints(9));
    }

    [TestMethod]
    public void AddPoints_CapsMarketTracksAtFifty()
    {
        Assert.AreEqual(50, EndOfBetaEvent.AddPoints(EndOfBetaEvent.Track.MarketListings, 49, 3));
        Assert.AreEqual(50, EndOfBetaEvent.AddPoints(EndOfBetaEvent.Track.MarketPurchases, 50, 1));
        Assert.AreEqual(102, EndOfBetaEvent.AddPoints(EndOfBetaEvent.Track.Arena, 99, 3));
        Assert.AreEqual(101, EndOfBetaEvent.AddPoints(EndOfBetaEvent.Track.Capstone, 100, 1));
    }

    [TestMethod]
    public void MarketTracks_CanReachTheTopTierTogether()
    {
        Assert.AreEqual(EndOfBetaEvent.TopTier, EndOfBetaEvent.MarketPointsCap * 2);
    }

    [TestMethod]
    public void Tiers_AreTenFiftyHundred()
    {
        CollectionAssert.AreEqual(new[] { 10, 50, 100 }, EndOfBetaEvent.Tiers);
        Assert.AreEqual(10, EndOfBetaEvent.NextTier(0));
        Assert.AreEqual(50, EndOfBetaEvent.NextTier(10));
        Assert.AreEqual(100, EndOfBetaEvent.NextTier(99));
        Assert.IsNull(EndOfBetaEvent.NextTier(100));
        Assert.AreEqual("4/10", EndOfBetaEvent.Progress(4));
        Assert.AreEqual("12/50", EndOfBetaEvent.Progress(12));
        Assert.AreEqual("100/100", EndOfBetaEvent.Progress(103));
    }

    [TestMethod]
    public void ListingCounts_NeedsFiveThousandPyreals()
    {
        Assert.IsFalse(EndOfBetaEvent.ListingCounts(new PlayerMarketListing { ListedPrice = 4999 }));
        Assert.IsTrue(EndOfBetaEvent.ListingCounts(new PlayerMarketListing { ListedPrice = 5000 }));
        Assert.IsFalse(EndOfBetaEvent.ListingCounts(null));
    }

    [TestMethod]
    public void RewardPoints_MarketAddsListingsAndPurchases()
    {
        int Points(EndOfBetaEvent.Track t) =>
            t switch
            {
                EndOfBetaEvent.Track.MarketListings => 25,
                EndOfBetaEvent.Track.MarketPurchases => 20,
                EndOfBetaEvent.Track.Arena => 7,
                _ => 0,
            };

        Assert.AreEqual(45, EndOfBetaEvent.RewardPoints(EndOfBetaEvent.MarketReward, Points));
        Assert.AreEqual(7, EndOfBetaEvent.RewardPoints(EndOfBetaEvent.ArenaReward, Points));
        Assert.AreEqual(0, EndOfBetaEvent.RewardPoints(EndOfBetaEvent.CapstoneReward, Points));
    }

    [TestMethod]
    public void OncePerAccount_KeepsTheBestAndSkipsUnknownAccounts()
    {
        var byAccount = EndOfBetaEvent.OncePerAccount([(5u, 3), (5u, 1), (6u, 1), (0u, 3), (6u, 1)]);

        Assert.AreEqual(2, byAccount.Count);
        Assert.AreEqual(3, byAccount[5]);
        Assert.AreEqual(1, byAccount[6]);
    }

    [TestMethod]
    public void QuestNames_AreAccountQuestsMatchingContent()
    {
        Assert.AreEqual("ACCOUNT_EndOfBetaArenaPoints", EndOfBetaEvent.PointsQuest(EndOfBetaEvent.Track.Arena));
        Assert.AreEqual("ACCOUNT_EndOfBetaMarketListingsPoints", EndOfBetaEvent.PointsQuest(EndOfBetaEvent.Track.MarketListings));

        // the weapon /style looks in the world database check these
        Assert.AreEqual("ACCOUNT_BetaArena10", EndOfBetaEvent.UnlockQuest(EndOfBetaEvent.ArenaReward, 10));
        Assert.AreEqual("ACCOUNT_BetaCapstone10", EndOfBetaEvent.UnlockQuest(EndOfBetaEvent.CapstoneReward, 10));
        Assert.AreEqual("ACCOUNT_BetaMarket100", EndOfBetaEvent.UnlockQuest(EndOfBetaEvent.MarketReward, 100));
        Assert.IsTrue(AccountQuestManager.IsAccountQuest(EndOfBetaEvent.UnlockQuest(EndOfBetaEvent.MarketReward, 50)));
        Assert.AreEqual("ACCOUNT_EndOfBetaEventLogin", EndOfBetaEvent.LoginQuest);
        Assert.IsTrue(AccountQuestManager.IsAccountQuest(EndOfBetaEvent.LoginQuest));
    }

    [TestMethod]
    public void EndOfBetaCommand_ShowsProgressAndUnlocks()
    {
        var quests = new AccountQuests(
            1,
            [
                new AccountQuestRegistry { AccountId = 1, QuestName = "ACCOUNT_EndOfBetaArenaPoints", NumTimesCompleted = 12 },
                new AccountQuestRegistry { AccountId = 1, QuestName = "ACCOUNT_BetaArena10", NumTimesCompleted = 1 },
                new AccountQuestRegistry { AccountId = 1, QuestName = "ACCOUNT_EndOfBetaCapstonePoints", NumTimesCompleted = 104 },
                new AccountQuestRegistry { AccountId = 1, QuestName = "ACCOUNT_BetaCapstone10", NumTimesCompleted = 1 },
                new AccountQuestRegistry { AccountId = 1, QuestName = "ACCOUNT_BetaCapstone50", NumTimesCompleted = 1 },
                new AccountQuestRegistry { AccountId = 1, QuestName = "ACCOUNT_BetaCapstone100", NumTimesCompleted = 1 },
                new AccountQuestRegistry { AccountId = 1, QuestName = "ACCOUNT_EndOfBetaMarketListingsPoints", NumTimesCompleted = 50 },
                new AccountQuestRegistry { AccountId = 1, QuestName = "ACCOUNT_EndOfBetaMarketPurchasesPoints", NumTimesCompleted = 4 },
                new AccountQuestRegistry { AccountId = 1, QuestName = "ACCOUNT_BetaMarket10", NumTimesCompleted = 1 },
                new AccountQuestRegistry { AccountId = 1, QuestName = "ACCOUNT_BetaMarket50", NumTimesCompleted = 1 },
                new AccountQuestRegistry { AccountId = 1, QuestName = "ACCOUNT_EndOfBetaListedItem100", NumTimesCompleted = EndOfBetaEvent.ListedItemPending },
                new AccountQuestRegistry { AccountId = 1, QuestName = "ACCOUNT_EndOfBetaListedItem101", NumTimesCompleted = EndOfBetaEvent.ListedItemPending },
                new AccountQuestRegistry { AccountId = 1, QuestName = "ACCOUNT_EndOfBetaListedItem102", NumTimesCompleted = EndOfBetaEvent.ListedItemEarned },
            ],
            persist: false
        );

        var lines = EndOfBetaCommand.Lines(quests);

        Assert.AreEqual("Login: log in while the event is on", lines.Single(l => l.StartsWith("Login")));
        StringAssert.StartsWith(lines.Single(l => l.StartsWith("Arena")), "Arena: 12/50 (10 unlocked)");
        StringAssert.StartsWith(lines.Single(l => l.StartsWith("Capstone")), "Capstone: 100/100 (10, 50, 100 unlocked)");
        StringAssert.Contains(lines.Single(l => l.StartsWith("Market")), "Market: 54/100 (10, 50 unlocked)");
        StringAssert.Contains(lines.Single(l => l.StartsWith("Market")), "listings sold or expired 50/50 (2 pending), purchases 4/50");
    }

    [TestMethod]
    public void CheckListing_CountsEachItemOnceAndKeepsPendingUnderTheCap()
    {
        Assert.AreEqual(EndOfBetaEvent.ListingResult.Pending, EndOfBetaEvent.CheckListing(null, 10, 5, counts: true));
        Assert.AreEqual(EndOfBetaEvent.ListingResult.NotCounted, EndOfBetaEvent.CheckListing(null, 0, 0, counts: false));
        Assert.AreEqual(
            EndOfBetaEvent.ListingResult.AlreadyCounted,
            EndOfBetaEvent.CheckListing(EndOfBetaEvent.ListedItemEarned, 3, 0, counts: true)
        );
        Assert.AreEqual(EndOfBetaEvent.ListingResult.TrackFull, EndOfBetaEvent.CheckListing(null, 45, 5, counts: true));
        Assert.AreEqual(EndOfBetaEvent.ListingResult.Pending, EndOfBetaEvent.CheckListing(null, 45, 4, counts: true));
    }

    [TestMethod]
    public void GetPendingListings_CountsOnlyPendingItems()
    {
        var quests = new AccountQuests(
            2,
            [
                new AccountQuestRegistry { AccountId = 2, QuestName = "ACCOUNT_EndOfBetaListedItem7", NumTimesCompleted = EndOfBetaEvent.ListedItemPending },
                new AccountQuestRegistry { AccountId = 2, QuestName = "ACCOUNT_EndOfBetaListedItem8", NumTimesCompleted = EndOfBetaEvent.ListedItemEarned },
                new AccountQuestRegistry { AccountId = 2, QuestName = "ACCOUNT_EndOfBetaArenaPoints", NumTimesCompleted = EndOfBetaEvent.ListedItemPending },
            ],
            persist: false
        );

        Assert.AreEqual(1, EndOfBetaEvent.GetPendingListings(quests));
        Assert.AreEqual("ACCOUNT_EndOfBetaListedItem7", EndOfBetaEvent.ListedItemQuest(7));
    }
}
