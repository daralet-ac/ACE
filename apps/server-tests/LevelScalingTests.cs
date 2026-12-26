using System;
using ACE.Server.Entity;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class LevelScalingTests
{
    // the highest level a player can reach
    private const int MaxLevel = 275;

    [TestMethod]
    public void AtLevel_StatsNeverGetWorseAsTheLevelGoesUp()
    {
        (string Name, Func<int, double> Stat)[] stats =
        [
            ("player health", level => LevelScaling.GetPlayerHealthAtLevel(level)),
            ("player armor/ward", level => LevelScaling.GetPlayerArmorWardAtLevel(level)),
            ("player attribute", level => LevelScaling.GetPlayerAttributeAtLevel(level)),
            ("player attack", level => LevelScaling.GetPlayerAttackSkillAtLevel(level)),
            ("player defense", level => LevelScaling.GetPlayerDefenseSkillAtLevel(level)),
            ("player boost", level => LevelScaling.GetPlayerBoostAtLevel(level)),
            ("monster health", level => LevelScaling.GetMonsterHealthAtLevel(level)),
            ("monster armor/ward", level => LevelScaling.GetMonsterArmorWardAtLevel(level)),
            // a lower resistance mod resists more
            ("player resistance", level => -LevelScaling.GetPlayerResistanceAtLevel(level)),
        ];

        foreach (var (name, stat) in stats)
        {
            for (var level = LevelScaling.MinimumScaledLevel; level < MaxLevel; level++)
            {
                Assert.IsTrue(stat(level + 1) >= stat(level), $"{name} drops from level {level} to {level + 1}");
            }
        }
    }

    [TestMethod]
    public void ArmorWard_ReferenceGearIsWorthWhatReferenceGearIsAtTheMonstersLevel()
    {
        // #1251: monster damage is authored against the target armor at the monster's level (TierPower),
        // so the monster's level cancels
        for (var playerLevel = LevelScaling.MinimumScaledLevel; playerLevel <= MaxLevel; playerLevel += 5)
        {
            for (var monsterLevel = LevelScaling.MinimumScaledLevel; monsterLevel <= playerLevel; monsterLevel += 5)
            {
                var ratio = LevelScaling.GetArmorWardModRatio(playerLevel, monsterLevel);

                // the player's side is read at their armor/ward gear level
                var gearLevel = LevelScaling.GetArmorWardGearLevel(playerLevel, monsterLevel);

                var average = SkillFormula.CalcArmorMod(TierPower.GetTargetArmor(gearLevel));
                var averageAtMonsterLevel = SkillFormula.CalcArmorMod(TierPower.GetTargetArmor(monsterLevel));

                Assert.AreEqual(averageAtMonsterLevel, average * ratio, 1e-5, $"level {playerLevel} vs {monsterLevel}");

                // and ward the same way against the reference ward
                var wardRatio = LevelScaling.GetArmorWardModRatio(playerLevel, monsterLevel, ward: true);
                Assert.AreEqual(
                    SkillFormula.CalcWardMod(TierPower.GetTargetWard(monsterLevel)),
                    SkillFormula.CalcWardMod(TierPower.GetTargetWard(gearLevel)) * wardRatio,
                    1e-5,
                    $"ward, level {playerLevel} vs {monsterLevel}"
                );

                // and gear above the reference keeps the same edge over it
                var good = SkillFormula.CalcArmorMod(TierPower.GetTargetArmor(gearLevel) * 1.5f);

                Assert.AreEqual(
                    good / average,
                    good * ratio / averageAtMonsterLevel,
                    1e-5,
                    $"level {playerLevel} vs {monsterLevel}"
                );
            }
        }
    }

    [TestMethod]
    public void ArmorWard_NothingChangesAtTheSameLevel()
    {
        for (var level = LevelScaling.MinimumScaledLevel; level <= MaxLevel; level++)
        {
            Assert.AreEqual(1.0f, LevelScaling.GetArmorWardModRatio(level, level), 1e-6, $"level {level}");
        }
    }

    [TestMethod]
    public void DamageTaken_AShroudedPlayerKillsInTheMonsterLevelsKillTime()
    {
        for (var playerLevel = LevelScaling.MinimumScaledLevel; playerLevel <= MaxLevel; playerLevel += 5)
        {
            for (var monsterLevel = LevelScaling.MinimumScaledLevel; monsterLevel <= playerLevel; monsterLevel += 5)
            {
                // a player in the target gear of their gear level kills a monster of that level in its kill time;
                // scaled to a lower monster, damage over its health gives the monster level's kill time
                var gearLevel = LevelScaling.GetDamageGearLevel(playerLevel, monsterLevel);

                var ratio = LevelScaling.GetDamageTakenRatio(playerLevel, monsterLevel, false);
                var killTime = TierPower.GetKillTime(gearLevel)
                    * TierPower.GetMonsterHealth(monsterLevel) / TierPower.GetMonsterHealth(gearLevel) / ratio;

                Assert.AreEqual(TierPower.GetKillTime(monsterLevel), killTime, 1e-3, $"level {playerLevel} vs {monsterLevel}");

                // fellowship dungeons use their own target, whatever the levels
                var fellowshipRatio = LevelScaling.GetDamageTakenRatio(playerLevel, monsterLevel, true);
                var fellowshipKillTime = TierPower.GetKillTime(gearLevel)
                    * TierPower.GetMonsterHealth(monsterLevel) / TierPower.GetMonsterHealth(gearLevel) / fellowshipRatio;

                Assert.AreEqual(TierPower.FellowshipKillTime, fellowshipKillTime, 1e-3, $"fellowship, level {playerLevel} vs {monsterLevel}");
            }
        }

        // the design's examples: Shrouded L100 vs L10 kills in the T1 time, and nothing changes at the same level
        Assert.AreEqual(1.0f, LevelScaling.GetDamageTakenRatio(50, 50, false), 1e-5);
        Assert.AreEqual(11.43f, TierPower.GetKillTime(10), 1e-3);
        Assert.AreEqual(17.14f, TierPower.FellowshipKillTime, 1e-3);
    }

    [TestMethod]
    public void GearLevel_DamageHalfwayFromTheTiersFirstLevelAndNeverBelowTheMonster()
    {
        // a level 15 or 19 in T1 gear deals damage judged at 12.5 or 14.5 against a level 10 capstone
        Assert.AreEqual(10f, LevelScaling.GetDamageGearLevel(10, 10), 1e-5);
        Assert.AreEqual(12.5f, LevelScaling.GetDamageGearLevel(15, 10), 1e-5);
        Assert.AreEqual(14.5f, LevelScaling.GetDamageGearLevel(19, 10), 1e-5);
        Assert.AreEqual(20f, LevelScaling.GetDamageGearLevel(20, 10), 1e-5);
        Assert.AreEqual(55f, LevelScaling.GetDamageGearLevel(60, 10), 1e-5);
        Assert.AreEqual(62f, LevelScaling.GetDamageGearLevel(74, 10), 1e-5);
        Assert.AreEqual(112.5f, LevelScaling.GetDamageGearLevel(125, 10), 1e-5);

        // never below the monster: a level 15 against a level 13 monster is judged at 13, so scaling changes nothing
        Assert.AreEqual(13f, LevelScaling.GetDamageGearLevel(15, 13), 1e-5);
        Assert.AreEqual(13f, LevelScaling.GetArmorWardGearLevel(15, 13), 1e-5);
        Assert.AreEqual(1.0f, LevelScaling.GetArmorWardModRatio(15, 13), 1e-6);
        Assert.AreEqual(1.0f, LevelScaling.GetDamageTakenRatio(15, 13, false), 1e-5);

        // a player below the monster (scaled up in a fellowship dungeon) keeps their own level
        Assert.AreEqual(8f, LevelScaling.GetDamageGearLevel(8, 10), 1e-5);
        Assert.AreEqual(8f, LevelScaling.GetArmorWardGearLevel(8, 10), 1e-5);
    }

    [TestMethod]
    public void GearLevel_ArmorAndWardAreJudgedAtTheTiersFirstLevel()
    {
        // armor and ward only change with the next tier's set: a level 19 in T1 armor is judged as a level 10 is, so
        // in a level 10 capstone their armor is worth what it is to a native level 10
        foreach (var level in new[] { 10, 15, 19 })
        {
            Assert.AreEqual(10f, LevelScaling.GetArmorWardGearLevel(level, 10), 1e-5, $"level {level}");
            Assert.AreEqual(1.0f, LevelScaling.GetArmorWardModRatio(level, 10), 1e-6, $"level {level}");
            Assert.AreEqual(1.0f, LevelScaling.GetArmorWardModRatio(level, 10, ward: true), 1e-6, $"ward, level {level}");
        }

        Assert.AreEqual(50f, LevelScaling.GetArmorWardGearLevel(74, 10), 1e-5);
        Assert.AreEqual(100f, LevelScaling.GetArmorWardGearLevel(125, 10), 1e-5);

        // judged at their own level, a level 19 needed 285 armor in a level 10 capstone, past the best T1 roll (200)
        Assert.IsTrue(TierPower.GetTargetArmor(19) > 200f);
        Assert.AreEqual(110f, TierPower.GetTargetArmor(LevelScaling.GetArmorWardGearLevel(19, 10)), 1e-3);
    }

    [TestMethod]
    public void Duel_TheHigherFighterAlsoLosesTheirWeaponTiersEdge()
    {
        // L100 (T7) hits L50 (T5): the health ratio, and weapons that are 4x as strong
        Assert.AreEqual(
            LevelScaling.GetDuelHealthRatio(100, 50) * 160f / 640f,
            LevelScaling.GetDuelDamageRatio(100, 50),
            1e-5
        );

        // the lower fighter only follows the health ratio, and nothing changes at the same level
        Assert.AreEqual(LevelScaling.GetDuelHealthRatio(50, 100), LevelScaling.GetDuelDamageRatio(50, 100), 1e-6);
        Assert.AreEqual(1.0f, LevelScaling.GetDuelDamageRatio(75, 75), 1e-6);
    }

    [TestMethod]
    public void Defense_KeepsThePlayersWholeAdvantageOverTheAverage()
    {
        // #1251: defense is lowered by the difference in averages, not scaled by their ratio
        const uint advantage = 75;

        for (var playerLevel = LevelScaling.MinimumScaledLevel; playerLevel <= MaxLevel; playerLevel += 5)
        {
            for (var monsterLevel = LevelScaling.MinimumScaledLevel; monsterLevel <= playerLevel; monsterLevel += 5)
            {
                var skill = (uint)LevelScaling.GetPlayerDefenseSkillAtLevel(playerLevel) + advantage;
                var scaled = LevelScaling.GetScaledDefenseSkill(skill, playerLevel, monsterLevel);

                Assert.AreEqual(
                    advantage,
                    scaled - (uint)LevelScaling.GetPlayerDefenseSkillAtLevel(monsterLevel),
                    $"level {playerLevel} vs {monsterLevel}"
                );
            }
        }
    }

    [TestMethod]
    public void Defense_NeverGoesBelowZero()
    {
        Assert.AreEqual(0u, LevelScaling.GetScaledDefenseSkill(5, MaxLevel, LevelScaling.MinimumScaledLevel));
        Assert.AreEqual(123u, LevelScaling.GetScaledDefenseSkill(123, 50, 50));
    }

    [TestMethod]
    public void FrigidAir_TakesTheSameShareOfHealthAsAtFifty()
    {
        Assert.AreEqual(1f, LevelScaling.GetFrigidDamageScalar(1));
        Assert.AreEqual(1f, LevelScaling.GetFrigidDamageScalar(50));

        for (var level = 51; level <= 125; level++)
        {
            Assert.AreEqual(
                50.0 / LevelScaling.GetPlayerHealthAtLevel(50),
                50.0 * LevelScaling.GetFrigidDamageScalar(level) / LevelScaling.GetPlayerHealthAtLevel(level),
                1e-6,
                $"level {level}"
            );
        }
    }

    [TestMethod]
    public void Tables_PlayerAttackAndDefenseMatchTheArchetypeSystem()
    {
        // monsters' attack and defense are a flat gap above these, so a Shrouded player scaled to a monster's level
        // gets the same evade odds a native does only while the two files agree
        CollectionAssert.AreEqual(Creature.avgPlayerPhysicalMagicDefense, LevelScaling.AvgPlayerAttackSkillPerTier);
        CollectionAssert.AreEqual(Creature.avgPlayerPhysicalMagicDefense, LevelScaling.AvgPlayerDefenseSkillPerTier);
    }
}
