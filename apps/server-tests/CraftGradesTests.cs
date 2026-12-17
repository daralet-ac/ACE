using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class CraftGradesTests
{
    [TestMethod]
    public void GradeWcids_InterleaveOldAndNew()
    {
        // Armor Padding: the four older items are grades 1, 3, 5 and 7
        CollectionAssert.AreEqual(
            new uint[] { 1052540, 1052716, 1052541, 1052717, 1052542, 1052718, 1052543 },
            CraftGrades.GetGradeWcids(0)
        );

        // Fur Lining, the last craft
        CollectionAssert.AreEqual(
            new uint[] { 1052632, 1052752, 1052633, 1052753, 1052634, 1052754, 1052635 },
            CraftGrades.GetGradeWcids(12)
        );
    }

    [TestMethod]
    public void IsGradedCraft_CoversEveryGrade()
    {
        Assert.IsTrue(CraftGrades.IsGradedCraft(1052540));
        Assert.IsTrue(CraftGrades.IsGradedCraft(1052754));
        Assert.IsTrue(CraftGrades.IsGradedCraft(1052599));
        Assert.IsFalse(CraftGrades.IsGradedCraft(1052755)); // Stiff Leather
        Assert.IsFalse(CraftGrades.IsGradedCraft(1052544)); // Boxed Leather Salvage
    }
}
