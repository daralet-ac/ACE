using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class TradeSkillLimitTests
{
    [TestMethod]
    public void QuestCompletions_FollowTheTrainedSkillsUpToTheLimit()
    {
        Assert.AreEqual(0, TradeSkillLimit.QuestCompletions(0));
        Assert.AreEqual(1, TradeSkillLimit.QuestCompletions(1));
        Assert.AreEqual(2, TradeSkillLimit.QuestCompletions(2));

        // the trainers refuse at exactly 2, so more must read as 2
        Assert.AreEqual(2, TradeSkillLimit.QuestCompletions(4));
        Assert.AreEqual(2, TradeSkillLimit.QuestCompletions(10));
    }

    [TestMethod]
    public void CanTrainAnother_StopsAtTheLimit()
    {
        Assert.IsTrue(TradeSkillLimit.CanTrainAnother(0));
        Assert.IsTrue(TradeSkillLimit.CanTrainAnother(1));
        Assert.IsFalse(TradeSkillLimit.CanTrainAnother(2));
        Assert.IsFalse(TradeSkillLimit.CanTrainAnother(4));
    }

    [TestMethod]
    public void IsTradeSkillQuest_IgnoresTheComment()
    {
        Assert.IsTrue(TradeSkillLimit.IsTradeSkillQuest("TradeSkill"));
        Assert.IsTrue(TradeSkillLimit.IsTradeSkillQuest("TradeSkill@2-2"));
        Assert.IsFalse(TradeSkillLimit.IsTradeSkillQuest("TradeSkillOther"));
        Assert.IsFalse(TradeSkillLimit.IsTradeSkillQuest(null));
    }
}
