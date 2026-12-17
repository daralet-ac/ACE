using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class ConsumableGradesTests
{
    [TestMethod]
    public void NewGradeOutputs_CastTheSameEssenceSpellAsTheOldBlock()
    {
        // grade 2 rows copy the layout of grade 1 rows, in their own block
        Assert.AreEqual(TrophyEssence.GetSpellIdForOutputWcid(1060000), TrophyEssence.GetSpellIdForOutputWcid(1064100));
        Assert.AreEqual(TrophyEssence.GetSpellIdForOutputWcid(1061323), TrophyEssence.GetSpellIdForOutputWcid(1065103));
        Assert.AreEqual(TrophyEssence.GetSpellIdForOutputWcid(1061319), TrophyEssence.GetSpellIdForOutputWcid(1065089 - 1064100 + 1060000));
        Assert.IsNotNull(TrophyEssence.GetSpellIdForOutputWcid(1066809)); // last new potion
        Assert.IsNull(TrophyEssence.GetSpellIdForOutputWcid(1066810));
        Assert.IsNull(TrophyEssence.GetSpellIdForOutputWcid(1066900)); // sudden foods carry no spell
    }

    [TestMethod]
    public void Consumables_AreRecognizedForEveryGrade()
    {
        Assert.IsTrue(TrophyEssence.IsCookConsumable(1053937)); // Gristly Steak
        Assert.IsTrue(TrophyEssence.IsCookConsumable(1064001)); // Stringy Steak
        Assert.IsTrue(TrophyEssence.IsCookConsumable(1064500)); // a new-grade essence food
        Assert.IsFalse(TrophyEssence.IsCookConsumable(1064000)); // a bundle
        Assert.IsTrue(TrophyEssence.IsAlchConsumable(1064023)); // Stamina Elixir
        Assert.IsTrue(TrophyEssence.IsAlchConsumable(1066000));
        Assert.IsFalse(TrophyEssence.IsAlchConsumable(1064001));
    }
}
