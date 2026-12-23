using ACE.Entity.Enum;
using ACE.Server.Entity;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class NamedPacksTests
{
    [TestMethod]
    public void KindOf_GoesByTheNameAnywhereInItInAnyCase()
    {
        Assert.AreEqual(NamedPackKind.SalvageCrate, NamedPacks.KindOf("Salvage Crate"));
        Assert.AreEqual(NamedPackKind.SalvageCrate, NamedPacks.KindOf("Large salvage crate"));
        Assert.AreEqual(NamedPackKind.Quiver, NamedPacks.KindOf("Hunter's Quiver"));
        Assert.AreEqual(NamedPackKind.ComponentPouch, NamedPacks.KindOf("component pouch"));
        Assert.AreEqual(NamedPackKind.TrophyPack, NamedPacks.KindOf("Trophy Pack"));
        Assert.AreEqual(NamedPackKind.ReagentPack, NamedPacks.KindOf("Reagent Pack"));

        Assert.AreEqual(NamedPackKind.None, NamedPacks.KindOf("Backpack"));
        Assert.AreEqual(NamedPackKind.None, NamedPacks.KindOf("Trophy Bag"));
        Assert.AreEqual(NamedPackKind.None, NamedPacks.KindOf(""));
        Assert.AreEqual(NamedPackKind.None, NamedPacks.KindOf((string)null));
    }

    [TestMethod]
    public void Takes_MatchesWhatSortFilesIntoEachPack()
    {
        Assert.IsTrue(NamedPacks.Takes(NamedPackKind.SalvageCrate, WeenieType.Salvage, false));
        Assert.IsTrue(NamedPacks.Takes(NamedPackKind.Quiver, WeenieType.Ammunition, false));
        Assert.IsTrue(NamedPacks.Takes(NamedPackKind.ComponentPouch, WeenieType.SpellComponent, false));
        Assert.IsTrue(NamedPacks.Takes(NamedPackKind.TrophyPack, WeenieType.Generic, true));

        Assert.IsFalse(NamedPacks.Takes(NamedPackKind.Quiver, WeenieType.MissileLauncher, false));
        Assert.IsFalse(NamedPacks.Takes(NamedPackKind.TrophyPack, WeenieType.Generic, false));
        Assert.IsFalse(NamedPacks.Takes(NamedPackKind.SalvageCrate, WeenieType.SpellComponent, false));
        Assert.IsFalse(NamedPacks.Takes(NamedPackKind.None, WeenieType.Salvage, true));
    }

    [TestMethod]
    public void ReagentPack_TakesMaterialsReagentsAndFletchingParts()
    {
        Assert.IsTrue(NamedPacks.Takes(NamedPackKind.ReagentPack, WeenieType.Stackable, false, 1052608)); // Crumbling Golem Rubble
        Assert.IsTrue(NamedPacks.Takes(NamedPackKind.ReagentPack, WeenieType.Stackable, false, 1052713)); // Iridescent Wing Membrane
        Assert.IsTrue(NamedPacks.Takes(NamedPackKind.ReagentPack, WeenieType.CraftTool, false, 5330)); // Acid Oil
        Assert.IsTrue(NamedPacks.Takes(NamedPackKind.ReagentPack, WeenieType.Stackable, false, 8037)); // Verdalim Plant
        Assert.IsTrue(NamedPacks.Takes(NamedPackKind.ReagentPack, WeenieType.CraftTool, false, 1052676)); // Tanner's Oil
        Assert.IsTrue(NamedPacks.Takes(NamedPackKind.ReagentPack, WeenieType.Stackable, false, 15297)); // Bundle of Long Sticks

        Assert.IsFalse(NamedPacks.Takes(NamedPackKind.ReagentPack, WeenieType.SpellComponent, false, 686)); // Copper Scarab
        Assert.IsFalse(NamedPacks.Takes(NamedPackKind.ReagentPack, WeenieType.Food, false, 1053936)); // Gristly Monster Steaks
        Assert.IsFalse(NamedPacks.Takes(NamedPackKind.ReagentPack, WeenieType.Ammunition, false, 1052001)); // Frog Crotch Arrow
        Assert.IsFalse(NamedPacks.Takes(NamedPackKind.TrophyPack, WeenieType.Stackable, false, 1052608));
    }

    [TestMethod]
    public void CategoryOf_NamesWhatEachPackCollects()
    {
        Assert.AreEqual(BankCategory.Salvage, NamedPacks.CategoryOf(NamedPackKind.SalvageCrate));
        Assert.AreEqual(BankCategory.Ammo, NamedPacks.CategoryOf(NamedPackKind.Quiver));
        Assert.AreEqual(BankCategory.Components, NamedPacks.CategoryOf(NamedPackKind.ComponentPouch));
        Assert.AreEqual(BankCategory.Trophies, NamedPacks.CategoryOf(NamedPackKind.TrophyPack));
        Assert.AreEqual(BankCategory.Animal, NamedPacks.CategoryOf(NamedPackKind.ReagentPack));
        Assert.AreEqual(BankCategory.None, NamedPacks.CategoryOf(NamedPackKind.None));
    }
}
