using System.Collections.Generic;
using System.Linq;
using ACE.Entity.Enum;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class CreateListTests
{
    private const int Kills = 100_000;

    private static PropertiesCreateList Row(uint wcid, float chance)
    {
        return new PropertiesCreateList
        {
            DestinationType = DestinationType.ContainTreasure,
            WeenieClassId = wcid,
            Shade = chance,
        };
    }

    /// <summary>
    /// The average number of each item dropped per kill.
    /// </summary>
    private static Dictionary<uint, double> DropRates(List<PropertiesCreateList> rows, float dropRateMod)
    {
        var counts = rows.Select(r => r.WeenieClassId).Distinct().ToDictionary(wcid => wcid, _ => 0);

        for (var i = 0; i < Kills; i++)
        {
            foreach (var item in Creature.CreateListSelect(rows, dropRateMod))
            {
                counts[item.WeenieClassId]++;
            }
        }

        return counts.ToDictionary(c => c.Key, c => (double)c.Value / Kills);
    }

    [TestMethod]
    [DataRow(1.0f)]
    [DataRow(1.1f)]
    [DataRow(1.13f)]
    [DataRow(1.27f)]
    [DataRow(1.5f)]
    [DataRow(1.77f)]
    public void CreateListSelect_SetAfterAnUnevenSetKeepsItsOdds(float dropRateMod)
    {
        List<PropertiesCreateList> rows =
        [
            // 0.125% used to round to a set total of 0.9999
            Row(1, 0.00125f), Row(0, 0.99875f),
            Row(11, 0.04f), Row(12, 0.05f), Row(13, 0.01f), Row(0, 0.9f),
            Row(21, 0.04f), Row(22, 0.05f), Row(23, 0.01f), Row(0, 0.9f),
        ];

        var rates = DropRates(rows, dropRateMod);

        Assert.AreEqual(0.04 * dropRateMod, rates[11], 0.005);
        Assert.AreEqual(0.05 * dropRateMod, rates[12], 0.005);
        Assert.AreEqual(0.04 * dropRateMod, rates[21], 0.005);
        Assert.AreEqual(0.05 * dropRateMod, rates[22], 0.005);
        Assert.AreEqual(0.01 * dropRateMod, rates[23], 0.003);
    }

    [TestMethod]
    [DataRow(1.0f)]
    [DataRow(1.2f)]
    [DataRow(1.5f)]
    [DataRow(2.0f)]
    [DataRow(2.3f)]
    public void CreateListSelect_GuaranteedSetsEachGetTheBonus(float dropRateMod)
    {
        List<PropertiesCreateList> rows =
        [
            Row(11, 0.4f), Row(12, 0.59f), Row(13, 0.009f), Row(14, 0.001f),
            Row(21, 0.4f), Row(22, 0.5f), Row(23, 0.1f),
            Row(31, 0.02f), Row(0, 0.98f),
        ];

        var rates = DropRates(rows, dropRateMod);

        Assert.AreEqual(dropRateMod, rates[11] + rates[12] + rates[13] + rates[14], 0.01);
        Assert.AreEqual(dropRateMod, rates[21] + rates[22] + rates[23], 0.01);
        Assert.AreEqual(0.4 * dropRateMod, rates[21], 0.015);
        Assert.AreEqual(0.02 * dropRateMod, rates[31], 0.004);
    }

    [TestMethod]
    public void BuildSets_SplitsAtEachFullSet()
    {
        var list = new CreateList(
        [
            Row(1, 0.04f), Row(2, 0.059f), Row(3, 0.0009f), Row(4, 0.0001f), Row(0, 0.9f),
            Row(5, 0.4f), Row(6, 0.59f), Row(7, 0.009f), Row(8, 0.001f),
            Row(9, 0.02f), Row(0, 0.98f),
        ]);

        CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2 }, list.ItemSets);
    }
}
