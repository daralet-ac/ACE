using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Server.Factories.Enum;
using ACE.Server.Factories.Tables;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class ArmorTypeChanceTests
{
    private static readonly TreasureArmorType[] LeofricsSets =
    [
        TreasureArmorType.OlthoiHeritage,
        TreasureArmorType.OlthoiCeldon,
        TreasureArmorType.OlthoiKoujia,
        TreasureArmorType.OlthoiAmuli
    ];

    [TestMethod]
    [DataRow(6)]
    [DataRow(7)]
    public void Loot_NeverRollsTheOlthoiSetsLeofricMakes(int tier)
    {
        foreach (var roll in new Func<int, TreasureArmorType>[]
                 { ArmorTypeChance.Roll, ArmorTypeChance.RollWarrior, ArmorTypeChance.RollRogue, ArmorTypeChance.RollCaster })
        {
            var rolled = new HashSet<TreasureArmorType>(Enumerable.Range(0, 5000).Select(_ => roll(tier)));

            Assert.IsFalse(rolled.Overlaps(LeofricsSets), string.Join(", ", rolled));
        }
    }
}
