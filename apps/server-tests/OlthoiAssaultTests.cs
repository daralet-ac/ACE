using ACE.Server.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class OlthoiAssaultTests
{
    private static readonly OlthoiAssaultRules Rules = new(3, 3, 900, 900, 1800, 10);

    [TestMethod]
    public void NoFrontWonFails()
    {
        var assault = new OlthoiAssault(Rules, 0);

        Assert.IsFalse(assault.Tick(899));
        Assert.IsTrue(assault.Tick(900));
        Assert.AreEqual(OlthoiAssaultPhase.None, assault.Phase);
        Assert.IsFalse(assault.Won);
    }

    [TestMethod]
    [DataRow(1, 3)]
    [DataRow(2, 2)]
    [DataRow(3, 1)]
    public void FrontsWonMeanFewerGuards(int won, int guards)
    {
        var assault = new OlthoiAssault(Rules, 0);
        WinFronts(assault, won);

        Assert.AreEqual(won == 3, assault.Tick(10), "it only moves on early when every front is won");
        assault.Tick(900);

        Assert.AreEqual(OlthoiAssaultPhase.Guards, assault.Phase);
        Assert.AreEqual(guards, assault.Guards);
    }

    [TestMethod]
    public void KillingTheGuardsWins()
    {
        var assault = new OlthoiAssault(Rules, 0);
        WinFronts(assault, 2);
        assault.Tick(900);

        assault.OnGuardKill([(1, 1)]);
        Assert.IsFalse(assault.Tick(901));

        assault.OnGuardKill([(1, 1)]);
        Assert.IsTrue(assault.Tick(902));
        Assert.IsTrue(assault.Won);
    }

    [TestMethod]
    public void GuardsLeftStandingLose()
    {
        var assault = new OlthoiAssault(Rules, 0);
        WinFronts(assault, 3);
        assault.Tick(10);

        Assert.IsFalse(assault.Tick(909));
        Assert.IsTrue(assault.Tick(910));
        Assert.IsFalse(assault.Won);
    }

    [TestMethod]
    public void CreditFollowsTheShareOfDamage()
    {
        var assault = new OlthoiAssault(Rules, 0);

        for (var i = 0; i < 3; i++)
        {
            assault.OnFrontKill(0, [(1, 0.9), (2, 0.1)]);
        }

        // the front is won, so this doesn't count
        assault.OnFrontKill(0, [(3, 1)]);
        assault.Tick(900);
        assault.OnGuardKill([(2, 0.2), (4, 0.8)]);

        CollectionAssert.AreEquivalent(new uint[] { 1, 2, 4 }, assault.GetCredited(2));
        CollectionAssert.AreEquivalent(new uint[] { 1, 4 }, assault.GetCredited(2.5));
    }

    [TestMethod]
    [DataRow(1, 15)]
    [DataRow(2, 30)]
    [DataRow(4, 60)]
    [DataRow(6, 60)]
    public void MoreFightersNeedMoreKills(int fighters, int needed)
    {
        var assault = new OlthoiAssault(new OlthoiAssaultRules(60, 15, 900, 900, 1800, 10), 0);
        var kills = 0;

        while (!assault.IsFrontWon(0))
        {
            assault.OnFrontKill(0, [((uint)(kills++ % fighters + 1), 1)]);
        }

        Assert.AreEqual(needed, kills);

        // the front is won, so one more fighter changes nothing
        assault.OnFrontKill(0, [(99, 1)]);
        Assert.IsTrue(assault.IsFrontWon(0));
    }

    [TestMethod]
    public void SoldiersAloneWinNothing()
    {
        var assault = new OlthoiAssault(Rules, 0);

        for (var i = 0; i < 100; i++)
        {
            assault.OnFrontKill(0, []);
        }

        Assert.IsFalse(assault.IsFrontWon(0));
    }

    [TestMethod]
    public void BuffSettingsAreReadAndMistakesLeftOut()
    {
        CollectionAssert.AreEquivalent(
            new[] { 6900, 6901 },
            System.Linq.Enumerable.ToArray(OlthoiBuffs.ParseSpells("6900, 6901, x,"))
        );

        var damage = OlthoiBuffs.ParseDamageSpells("6900:0.05, 6901:0.075, 6902, x:1");
        Assert.AreEqual(2, damage.Count);
        Assert.AreEqual(0.05f, damage[6900]);
        Assert.AreEqual(0.075f, damage[6901]);
        Assert.AreEqual(0, OlthoiBuffs.ParseDamageSpells("").Count);
    }

    private static void WinFronts(OlthoiAssault assault, int fronts)
    {
        for (var front = 0; front < fronts; front++)
        {
            for (var i = 0; i < 3; i++)
            {
                assault.OnFrontKill(front, [(1, 1)]);
            }
        }
    }
}
