using ACE.Server.Commands.DeveloperCommands;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class GodStateTests
{
    private static int GodStateLength(int skills)
    {
        return God.GodStateFixedPieces + (skills * God.GodStatePiecesPerSkill) + 1;
    }

    [TestMethod]
    public void OldSkillCount_StillValid()
    {
        // 31 skills, the count the old fixed length of 205 assumed, so saved GodStates still load
        Assert.AreEqual(205, GodStateLength(31));
        Assert.IsTrue(God.IsValidGodStateLength(205));
    }

    [TestMethod]
    public void AddedSkills_AreValid()
    {
        // Weaving made it 32; more trade skills will raise it again
        Assert.IsTrue(God.IsValidGodStateLength(GodStateLength(32)));
        Assert.IsTrue(God.IsValidGodStateLength(GodStateLength(33)));
    }

    [TestMethod]
    public void BrokenStrings_AreRejected()
    {
        Assert.IsFalse(God.IsValidGodStateLength(GodStateLength(32) - 1));
        Assert.IsFalse(God.IsValidGodStateLength(GodStateLength(32) + 2));
        Assert.IsFalse(God.IsValidGodStateLength(God.GodStateFixedPieces + 1));
        Assert.IsFalse(God.IsValidGodStateLength(0));
    }
}
