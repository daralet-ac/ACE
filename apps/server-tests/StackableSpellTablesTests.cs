using System;
using ACE.Entity.Enum;
using ACE.Server.Factories.Tables;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class StackableSpellTablesTests
{
    [TestMethod]
    public void MaximumsCompoundAndVulnerabilitiesDont()
    {
        Assert.IsTrue(StackableSpellTables.IsCompounding(SpellId.OlthoiStaminaDebuff));
        Assert.IsTrue(StackableSpellTables.IsCompounding(SpellId.OlthoiManaDebuff));
        Assert.IsTrue(StackableSpellTables.IsCompounding(SpellId.OlthoiHealthDebuff));
        Assert.IsFalse(StackableSpellTables.IsCompounding(SpellId.OlthoiDefenseDebuff));
        Assert.IsFalse(StackableSpellTables.IsCompounding(SpellId.OlthoiAcidVulnerability));
        Assert.IsFalse(StackableSpellTables.IsCompounding(SpellId.Frostbite));
    }

    [TestMethod]
    public void OnlyTheAcidsIgnoreFellowships()
    {
        foreach (var debuff in StackableSpellTables.OlthoiNorthDebuffs)
        {
            Assert.IsTrue(StackableSpellTables.IgnoresFellowship(debuff));
        }

        Assert.IsFalse(StackableSpellTables.IgnoresFellowship(SpellId.Frostbite));
        Assert.IsFalse(StackableSpellTables.IgnoresFellowship(SpellId.OlthoiQueenAcidVulnerability));
    }

    [TestMethod]
    public void EachStackTakesItsShareOfWhatIsLeft()
    {
        // SpellStacks is one less than the stacks a player sees
        Assert.AreEqual(0.97f, StackableSpellTables.CompoundedStatMod(0.97f, 0), 1e-6f);
        Assert.AreEqual(0.737f, StackableSpellTables.CompoundedStatMod(0.97f, 9), 1e-3f);
        Assert.AreEqual(0.218f, StackableSpellTables.CompoundedStatMod(0.97f, 49), 1e-3f);
        Assert.IsTrue(StackableSpellTables.CompoundedStatMod(0.97f, 499) > 0);
    }

    [TestMethod]
    public void StacksAreWeightedByDamage()
    {
        // a cursed player who tags along adds little
        Assert.AreEqual(3, StackableSpellTables.WeightedStacks(new[] { (90.0, 0u), (10.0, 30u) }), 1e-9);
        Assert.AreEqual(30, StackableSpellTables.WeightedStacks(new[] { (50.0, 30u) }), 1e-9);
        Assert.AreEqual(0, StackableSpellTables.WeightedStacks(Array.Empty<(double, uint)>()));
        Assert.AreEqual(0, StackableSpellTables.WeightedStacks(new[] { (0.0, 30u) }));
    }
}
