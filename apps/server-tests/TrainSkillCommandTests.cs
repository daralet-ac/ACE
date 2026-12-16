using ACE.Entity.Enum;
using ACE.Server.Commands.DeveloperCommands;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class TrainSkillCommandTests
{
    [TestMethod]
    public void TryParseSkill_TakesTheEnumName()
    {
        Assert.IsTrue(TrainSkill.TryParseSkill("Weaponsmithing", out var skill));
        Assert.AreEqual(Skill.Weaponsmithing, skill);
    }

    [TestMethod]
    public void TryParseSkill_IgnoresCaseAndSpaces()
    {
        Assert.IsTrue(TrainSkill.TryParseSkill("two handed combat", out var skill));
        Assert.AreEqual(Skill.TwoHandedCombat, skill);
    }

    [TestMethod]
    public void TryParseSkill_TakesTheDisplayName()
    {
        // the enum is PhysicalDefense, the client calls it Melee Defense
        Assert.IsTrue(TrainSkill.TryParseSkill("Melee Defense", out var skill));
        Assert.AreEqual(Skill.PhysicalDefense, skill);
    }

    [TestMethod]
    public void TryParseSkill_RefusesNoneAndUnknownNames()
    {
        Assert.IsFalse(TrainSkill.TryParseSkill("None", out _));
        Assert.IsFalse(TrainSkill.TryParseSkill("Basket Weaving", out _));
        Assert.IsFalse(TrainSkill.TryParseSkill("", out _));
    }
}
