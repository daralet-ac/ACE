using System.Collections.Generic;
using ACE.Server.Commands.DeveloperCommands;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class ItemLookupTests
{
    private static readonly List<string> Pack = new()
    {
        "Furrier's Kit",
        "Coarse Fur",
        "Fur",
        "Thick Fur",
        "Tattered Beast Hide",
    };

    [TestMethod]
    public void TrySplit_SplitsAtTheWord()
    {
        Assert.IsTrue(ItemLookup.TrySplit("Tanning Kit on Tattered Beast Hide", "on", out var first, out var second));
        Assert.AreEqual("Tanning Kit", first);
        Assert.AreEqual("Tattered Beast Hide", second);
    }

    [TestMethod]
    public void TrySplit_IgnoresCaseAndUsesTheFirstWord()
    {
        Assert.IsTrue(ItemLookup.TrySplit("Throwing Axe ON Stone on Shelf", "on", out var first, out var second));
        Assert.AreEqual("Throwing Axe", first);
        Assert.AreEqual("Stone on Shelf", second);
    }

    [TestMethod]
    public void TrySplit_NeedsTheWordOnItsOwnAndBothSides()
    {
        // "on" inside a name isn't a separator
        Assert.IsFalse(ItemLookup.TrySplit("Onyx Cutting Tool", "on", out _, out _));
        Assert.IsFalse(ItemLookup.TrySplit("0x80001490", "on", out _, out _));
        Assert.IsFalse(ItemLookup.TrySplit("Arrows into ", "into", out _, out _));
    }

    [TestMethod]
    public void TryParseGuid_ReadsHexAndNumbers()
    {
        Assert.IsTrue(ItemLookup.TryParseGuid("0x80001490", out var hex));
        Assert.AreEqual(0x80001490u, hex);

        Assert.IsTrue(ItemLookup.TryParseGuid("0X8000148f", out var mixedCase));
        Assert.AreEqual(0x8000148Fu, mixedCase);

        Assert.IsTrue(ItemLookup.TryParseGuid("2147488912", out var number));
        Assert.AreEqual(2147488912u, number);
    }

    [TestMethod]
    public void TryParseGuid_RejectsNames()
    {
        Assert.IsFalse(ItemLookup.TryParseGuid("Fur", out _));
        Assert.IsFalse(ItemLookup.TryParseGuid("0xZZ", out _));
        Assert.IsFalse(ItemLookup.TryParseGuid("-5", out _));
    }

    [TestMethod]
    public void MatchNames_ExactMatchWins()
    {
        // "Fur" is also part of Furrier's Kit, Coarse Fur and Thick Fur
        CollectionAssert.AreEqual(new List<int> { 2 }, ItemLookup.MatchNames(Pack, "fur"));
    }

    [TestMethod]
    public void MatchNames_FallsBackToPartOfTheName()
    {
        CollectionAssert.AreEqual(new List<int> { 4 }, ItemLookup.MatchNames(Pack, "beast hide"));
        CollectionAssert.AreEqual(new List<int> { 0 }, ItemLookup.MatchNames(Pack, "furrier"));
    }

    [TestMethod]
    public void MatchNames_ListsEveryPartialMatch()
    {
        // no exact match, so every name containing the text, in pack order
        CollectionAssert.AreEqual(new List<int> { 0, 1, 2, 3 }, ItemLookup.MatchNames(Pack, "fu"));
    }

    [TestMethod]
    public void MatchNames_NothingMatches()
    {
        Assert.AreEqual(0, ItemLookup.MatchNames(Pack, "Iron").Count);
    }
}
