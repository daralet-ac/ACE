using System.Collections.Generic;
using System.Linq;
using ACE.Database.Models.World;
using ACE.Server.Managers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class ContentSwitchTests
{
    private static readonly List<ContentSwitch> Rows =
    [
        new() { Switch = "a", Kind = "instance", Target = 1, OffWeenie = 0 },
        new() { Switch = "a", Kind = "instance", Target = 2, OffWeenie = 20 },
        new() { Switch = "a", Kind = "instance", Target = 3, OnWeenie = 0 },
        new() { Switch = "a", Kind = "encounter", Landblock = 0x4199, Target = 0x0203, OffWeenie = 5 },
        new() { Switch = "a", Kind = "weenie", Target = 70, OffWeenie = 71 },
    ];

    private static List<LandblockInstance> Placed() =>
        [.. new uint[] { 1, 2, 3, 4 }.Select(g => new LandblockInstance { Guid = g, WeenieClassId = 100 + g, OriginX = g })];

    private static string Describe(IEnumerable<LandblockInstance> list) =>
        string.Join(" ", list.Select(i => $"{i.Guid}:{i.WeenieClassId}@{i.OriginX}"));

    [TestMethod]
    public void Off_HidesNewObjects_AndPutsTheOldOnesBack()
    {
        var placed = Placed();

        Assert.AreEqual("2:20@2 3:103@3 4:104@4", Describe(new ContentSwitchRules(Rows, _ => false).Apply(placed)));

        // the list is the world database's cache
        Assert.AreEqual("1:101@1 2:102@2 3:103@3 4:104@4", Describe(placed));
    }

    [TestMethod]
    public void On_KeepsNewObjects_AndRemovesWhatHeldThemBack()
    {
        Assert.AreEqual("1:101@1 2:102@2 4:104@4", Describe(new ContentSwitchRules(Rows, _ => true).Apply(Placed())));
    }

    [TestMethod]
    public void EncounterRules_OnlyCountInTheirCell()
    {
        static Encounter At(int landblock, int cellX, int cellY) =>
            new() { Landblock = landblock, CellX = cellX, CellY = cellY, WeenieClassId = 50 };

        var off = new ContentSwitchRules(Rows, _ => false);
        var on = new ContentSwitchRules(Rows, _ => true);

        Assert.AreEqual(5u, off.EncounterWeenie(At(0x4199, 2, 3)));
        Assert.AreEqual(50u, off.EncounterWeenie(At(0x4198, 2, 3)));
        Assert.AreEqual(50u, off.EncounterWeenie(At(0x4199, 3, 2)));
        Assert.AreEqual(50u, on.EncounterWeenie(At(0x4199, 2, 3)));
    }

    [TestMethod]
    public void WeenieRules_AreOnlyThereWhileOff()
    {
        Assert.AreEqual(71u, new ContentSwitchRules(Rows, _ => false).Weenies[70]);
        Assert.AreEqual(0, new ContentSwitchRules(Rows, _ => true).Weenies.Count);
    }

    [TestMethod]
    public void EachSwitch_DecidesItsOwnRules()
    {
        var rows = Rows.Append(new ContentSwitch { Switch = "b", Kind = "instance", Target = 4, OffWeenie = 0 }).ToList();

        Assert.AreEqual("1:101@1 2:102@2", Describe(new ContentSwitchRules(rows, name => name == "a").Apply(Placed())));
    }

    [TestMethod]
    public void NoRules_GivesBackTheSameList()
    {
        var placed = Placed();

        Assert.AreSame(placed, new ContentSwitchRules([], _ => false).Apply(placed));
    }
}
