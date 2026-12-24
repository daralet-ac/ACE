using System;
using System.Collections.Generic;
using System.Threading;
using TreasureDeath = ACE.Database.Models.World.TreasureDeath;
using System.Linq;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Factories;
using ACE.Server.Factories.Tables;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class SigilTrinketTests
{
    [TestMethod]
    public void Paces_MeetEndToEnd()
    {
        Assert.AreEqual(5, SigilTrinketPace.Fast.MinCooldown);
        Assert.AreEqual(SigilTrinketPace.Fast.MaxCooldown, SigilTrinketPace.Standard.MinCooldown);
        Assert.AreEqual(SigilTrinketPace.Standard.MaxCooldown, SigilTrinketPace.Long.MinCooldown);
        Assert.AreEqual(40, SigilTrinketPace.Long.MaxCooldown);
    }

    [TestMethod]
    public void MigratePace_KeepsHowGoodTheRollWas()
    {
        // Might, Standard to Standard: the best and worst rolls stay the best and worst
        AssertMigrates(Compass(0, 10, 0.75), 10, 0.75);
        AssertMigrates(Compass(0, 20, 0.25), 20, 0.50);

        // Aggression, now Fast
        var aggression = Compass(1, 16, 0.50);
        AssertMigrates(aggression, 8, 0.875);
        Assert.AreEqual(1000, (int)aggression.MaxStructure);

        // only once
        TrinketTinkering.MigratePace(aggression);
        Assert.AreEqual(8, aggression.CooldownDuration.Value, 1e-9);
        Assert.AreEqual(1000, (int)aggression.MaxStructure);

        // Duplication, now Long
        var duplication = Scarab(0, 40, 0.10);
        duplication.Structure = 1;
        TrinketTinkering.MigratePace(duplication);
        Assert.AreEqual(250, (int)duplication.MaxStructure);
        Assert.AreEqual(1, (int)duplication.Structure);
        duplication.OnLevelUp();
        Assert.AreEqual(275, (int)duplication.MaxStructure);

        AssertMigrates(Scarab(0, 40, 0.10), 40, 0.75);
        AssertMigrates(Scarab(0, 20, 0.30), 20, 1.00);

        // Crushing's chance was upside down: 70% was the best roll
        AssertMigrates(Scarab(2, 10, 0.70), 10, 0.75);
        AssertMigrates(Scarab(2, 10, 0.90), 10, 0.50);
    }

    [TestMethod]
    public void MigratePace_KeepsTinkers()
    {
        var trinket = Compass(1, 16, 0.50);
        trinket.CooldownDuration = 15;
        trinket.SigilTrinketTriggerChance = 0.55;
        trinket.SetProperty(PropertyFloat.SigilTrinketTinkerCooldown, 1.0);
        trinket.SetProperty(PropertyFloat.SigilTrinketTinkerTriggerChance, 0.05);

        TrinketTinkering.MigratePace(trinket);
        Assert.AreEqual(7.5, trinket.CooldownDuration.Value, 1e-9);
        Assert.AreEqual(0.925, trinket.SigilTrinketTriggerChance.Value, 1e-9);

        TrinketTinkering.Revert(trinket);
        Assert.AreEqual(8, trinket.CooldownDuration.Value, 1e-9);
        Assert.AreEqual(0.875, trinket.SigilTrinketTriggerChance.Value, 1e-9);
    }

    [TestMethod]
    public void MigrateGogglesColor_GivesOldGogglesTheirNewColor()
    {
        foreach (
            var (skill, effectId, oldColor, newColor) in new[]
            {
                (Skill.Perception, (int)SigilTrinketPerceptionEffect.Exposure, "red", "yellow"),
                (Skill.Deception, (int)SigilTrinketDeceptionEffect.Avoidance, "black", "green"),
                (Skill.Deception, (int)SigilTrinketDeceptionEffect.Treachery, "green", "red")
            }
        )
        {
            var icons = SigilTrinketConfig.IconColorIds[(int)SigilTrinketType.Goggles];
            var trinket = WithEffect(SigilTrinketType.Goggles, [skill], effectId, 10, 0.75);
            trinket.IconId = icons[oldColor];

            TrinketTinkering.MigrateGogglesColor(trinket);

            Assert.AreEqual(icons[newColor], trinket.IconId);
            Assert.AreEqual(SigilTrinketConfig.PaletteTemplateColors[newColor], trinket.PaletteTemplate);
        }
    }

    [TestMethod]
    public void Stabilizing_ClampsToThePace()
    {
        var trinket = Scarab(0, 90, 0.10);
        StabilizationDevice.ClampSigilStatsToGenerationBounds(trinket);
        Assert.AreEqual(40, trinket.CooldownDuration.Value, 1e-9);
        Assert.AreEqual(0.75, trinket.SigilTrinketTriggerChance.Value, 1e-9);
    }

    [TestMethod]
    public void LevelUp_NeverPassesTheCooldownFloorOrFullChance()
    {
        var trinket = Compass(1, 5, 0.99);
        for (var i = 0; i < 100; i++)
        {
            trinket.OnLevelUp();
        }

        Assert.AreEqual(2.5, trinket.CooldownDuration.Value, 1e-9);
        Assert.AreEqual(1.0, trinket.SigilTrinketTriggerChance.Value, 1e-9);
    }

    [TestMethod]
    public void EveryEffectHasAPaceAndRangesFromBefore()
    {
        var count = 0;
        foreach (SigilTrinketType type in Enum.GetValues<SigilTrinketType>())
        {
            foreach (var (mapName, _) in SigilTrinketConfig.GetCandidates((int)type))
            {
                Assert.IsTrue(SigilTrinketConfig.TryGetMap(mapName, out var map), mapName);
                foreach (var config in map.Values)
                {
                    count++;
                    Assert.IsNotNull(config.Pace, config.NameSuffix);
                    var isException = config.NameSuffix is " of Duplication" or " of Crushing" or " of Reduction" or " of Evasion" or " of Absorption";
                    var before = SigilTrinketConfig.GetRangesBeforePaces(config);
                    Assert.AreEqual(isException, before != new SigilTrinketConfig.RolledRanges(20, 0.25, 0.75), config.NameSuffix);
                }
            }
        }

        Assert.AreEqual(36, count);
    }

    [TestMethod]
    public void EverySkillHasFourEffects_WithTheirOwnNameAndIcon()
    {
        var effectsPerSkill = new Dictionary<Skill, int>();

        foreach (SigilTrinketType type in Enum.GetValues<SigilTrinketType>())
        {
            var icons = new HashSet<uint>();
            var names = new HashSet<string>();

            foreach (var (mapName, skills) in SigilTrinketConfig.GetCandidates((int)type))
            {
                SigilTrinketConfig.TryGetMap(mapName, out var map);

                foreach (var skill in skills)
                {
                    effectsPerSkill[skill] = effectsPerSkill.GetValueOrDefault(skill) + SigilTrinketConfig.GetRollableEffectIds(map).Count;
                }

                foreach (var config in map.Values)
                {
                    var icon = SigilTrinketConfig.IconColorIds[(int)type][config.IconColorKey];
                    Assert.AreNotEqual(0u, icon, config.NameSuffix);
                    Assert.IsTrue(icons.Add(icon), $"{type}{config.NameSuffix} has another effect's icon");
                    Assert.IsTrue(names.Add(config.NameSuffix), config.NameSuffix);
                    Assert.IsTrue(SigilTrinketConfig.PaletteTemplateColors.ContainsKey(config.PaletteKey), config.NameSuffix);
                }
            }
        }

        foreach (var (skill, count) in effectsPerSkill)
        {
            Assert.AreEqual(4, count, skill.ToString());
        }

        Assert.AreEqual(10, effectsPerSkill.Count);
    }

    [TestMethod]
    public void WarScarabs_OfDuplicationAndShielding_BecomeShared()
    {
        foreach (
            var (warEffect, effect) in new[]
            {
                (SigilTrinketWarMagicEffect.Duplicate, SigilTrinketLifeWarMagicEffect.Duplicate),
                (SigilTrinketWarMagicEffect.Shielding, SigilTrinketLifeWarMagicEffect.Shielding)
            }
        )
        {
            var owned = WithEffect(SigilTrinketType.Scarab, [Skill.WarMagic], (int)warEffect, 30, 0.8);
            TrinketTinkering.MigrateSharedScarab(owned);

            // a box from before it was shared
            var boxed = WithEffect(SigilTrinketType.Scarab, null, 0, 30, 0.8);
            Assert.IsTrue(Roll(boxed, (int)warEffect, [Skill.WarMagic]));

            foreach (var scarab in new[] { owned, boxed })
            {
                Assert.AreEqual((int)effect, scarab.SigilTrinketEffectId);
                CollectionAssert.AreEquivalent(new[] { Skill.LifeMagic, Skill.WarMagic }, scarab.AllowedSpecializedSkills);
                Assert.IsTrue(SigilTrinketConfig.TryGetConfig(scarab, out var config));
                Assert.AreEqual(config.UseText, scarab.Use);
                Assert.IsFalse(config.Retired);
            }

            Assert.AreEqual(30, owned.CooldownDuration);
            Assert.AreEqual(0.8, owned.SigilTrinketTriggerChance);
        }

        // Detonation has the same number as the shared Shielding
        var detonation = WithEffect(SigilTrinketType.Scarab, [Skill.WarMagic], (int)SigilTrinketWarMagicEffect.Detonate, 15, 0.6);
        TrinketTinkering.MigrateSharedScarab(detonation);
        CollectionAssert.AreEqual(new[] { Skill.WarMagic }, detonation.AllowedSpecializedSkills);
        Assert.AreEqual((int)SigilTrinketWarMagicEffect.Detonate, detonation.SigilTrinketEffectId);
    }

    [TestMethod]
    public void Shielding_TriggersForLifeAndWar()
    {
        foreach (var skill in new[] { Skill.LifeMagic, Skill.WarMagic })
        {
            var cast = new SigilTrinketEvent { Skill = skill, EffectId = SigilTrinketLifeWarMagicEffect.Shielding };
            Assert.IsTrue(cast.SigilTrinketValidationChecks(LifeWarScarab(SigilTrinketLifeWarMagicEffect.Shielding)));
            Assert.IsFalse(cast.SigilTrinketValidationChecks(LifeWarScarab(SigilTrinketLifeWarMagicEffect.Duplicate)));
        }
    }

    [TestMethod]
    [DataRow(Skill.WarMagic, SpellType.Projectile, SpellCategory.FireMissile, 0, true, DisplayName = "War bolt")]
    [DataRow(Skill.WarMagic, SpellType.Enchantment, SpellCategory.Undef, 0, false, DisplayName = "War enchantment")]
    [DataRow(Skill.LifeMagic, SpellType.Boost, SpellCategory.HealthRaising, 0, true, DisplayName = "Heal, Harm")]
    [DataRow(Skill.LifeMagic, SpellType.FellowBoost, SpellCategory.HealthRaising, 0, true, DisplayName = "Heal Fellowship")]
    [DataRow(Skill.LifeMagic, SpellType.LifeProjectile, SpellCategory.Undef, 0, true, DisplayName = "Martyr's Hecatomb")]
    [DataRow(
        Skill.LifeMagic,
        SpellType.Transfer,
        SpellCategory.Undef,
        (int)(TransferFlags.TargetSource | TransferFlags.CasterDestination),
        true,
        DisplayName = "Drain"
    )]
    [DataRow(
        Skill.LifeMagic,
        SpellType.Transfer,
        SpellCategory.Undef,
        (int)(TransferFlags.CasterSource | TransferFlags.TargetDestination),
        false,
        DisplayName = "Infuse"
    )]
    [DataRow(
        Skill.LifeMagic,
        SpellType.Transfer,
        SpellCategory.Undef,
        (int)(TransferFlags.CasterSource | TransferFlags.CasterDestination),
        false,
        DisplayName = "Stamina to Mana Self"
    )]
    [DataRow(Skill.LifeMagic, SpellType.Enchantment, SpellCategory.Undef, 0, false, DisplayName = "Vitality Mend")]
    public void Duplication_CopiesSpellsThatActOnTheSpot(
        Skill skill,
        SpellType type,
        SpellCategory category,
        int transferFlags,
        bool expected
    )
    {
        Assert.AreEqual(expected, SigilTrinket.CanDuplicate(skill, type, category, (TransferFlags)transferFlags));
    }

    [TestMethod]
    public void RetiredScarabs_KeepWorking_ButDoNotDrop()
    {
        var retired = new[] { " of Artifice", " of Growth", " of Intensity", " of Reduction" };

        foreach (var (mapName, skills) in SigilTrinketConfig.GetCandidates((int)SigilTrinketType.Scarab))
        {
            SigilTrinketConfig.TryGetMap(mapName, out var map);
            foreach (var (effectId, config) in map)
            {
                Assert.AreEqual(retired.Contains(config.NameSuffix), config.Retired, config.NameSuffix);

                // a box always gives its effect, and the trinket is read as that effect
                var boxed = WithEffect(SigilTrinketType.Scarab, null, 0, 10, 0.75);
                Assert.IsTrue(Roll(boxed, effectId, skills));
                Assert.IsTrue(SigilTrinketConfig.TryGetConfig(boxed, out var found));
                Assert.AreSame(config, found);
            }
        }

        var dropped = new HashSet<string>();
        for (var i = 0; i < 500; i++)
        {
            var loot = WithEffect(SigilTrinketType.Scarab, null, 0, 10, 0.75);
            Assert.IsTrue(Roll(loot, null, null));
            SigilTrinketConfig.TryGetConfig(loot, out var config);
            Assert.IsFalse(config.Retired, config.NameSuffix);
            dropped.Add(config.NameSuffix);
        }

        Assert.AreEqual(6, dropped.Count);
    }

    private static bool Roll(SigilTrinket trinket, int? effectId, List<Skill> skills)
    {
        return LootGenerationFactory.TryApplyRandomMatchingMap(
            new TreasureDeath { Tier = 4 },
            trinket,
            effectId,
            SigilTrinketConfig.GetCandidates((int)SigilTrinketType.Scarab),
            skills
        );
    }

    private static SigilTrinket LifeWarScarab(SigilTrinketLifeWarMagicEffect effect)
    {
        return WithEffect(SigilTrinketType.Scarab, [Skill.LifeMagic, Skill.WarMagic], (int)effect, 10, 0.75);
    }

    [TestMethod]
    public void NewEffects_AreConfiguredUnderTheirOwnId()
    {
        var checkedByCaller = 0;

        foreach (
            var (map, effectType) in new[]
            {
                (SigilTrinketConfig.ShieldTwohandedCompass, typeof(SigilTrinketShieldTwohandedCombatEffect)),
                (SigilTrinketConfig.ShieldCompass, typeof(SigilTrinketShieldEffect)),
                (SigilTrinketConfig.TwohandedCompass, typeof(SigilTrinketTwohandedCombatEffect)),
                (SigilTrinketConfig.DualWieldMissilePuzzleBox, typeof(SigilTrinketDualWieldMissileEffect)),
                (SigilTrinketConfig.DualWieldPuzzleBox, typeof(SigilTrinketDualWieldEffect)),
                (SigilTrinketConfig.MissilePuzzleBox, typeof(SigilTrinketMissileEffect)),
                (SigilTrinketConfig.PhysicalDefensePocketWatch, typeof(SigilTrinketPhysicalDefenseEffect)),
                (SigilTrinketConfig.MagicDefenseTop, typeof(SigilTrinketMagicDefenseEffect)),
                (SigilTrinketConfig.PerceptionGoggles, typeof(SigilTrinketPerceptionEffect)),
                (SigilTrinketConfig.DeceptionGoggles, typeof(SigilTrinketDeceptionEffect))
            }
        )
        {
            foreach (var (effectId, config) in map)
            {
                var effect = (Enum)Enum.ToObject(effectType, effectId);
                Assert.AreEqual(config.NameSuffix, $" of {effect}".Replace("SwiftKiller", "Swift Killer"));

                if (SigilTrinketEvent.IsCheckedByCaller(effect))
                {
                    checkedByCaller++;
                }
            }
        }

        Assert.AreEqual(17, checkedByCaller);

        // these share numeric values with the new effects
        Assert.IsFalse(SigilTrinketEvent.IsCheckedByCaller(SigilTrinketWarMagicEffect.Crushing));
        Assert.IsFalse(SigilTrinketEvent.IsCheckedByCaller(SigilTrinketLifeMagicEffect.CastVitalRate));
    }

    [TestMethod]
    public void NewBuffs_HaveASpellForEveryWeaponTier()
    {
        foreach (
            var spell in new[]
            {
                SpellId.SigilTrinketShield1,
                SpellId.SigilTrinketDamageBoost,
                SpellId.SigilTrinketCriticalChanceBoost,
                SpellId.SwiftKillerSelf1,
                SpellId.AcidProtectionSelf1,
                SpellId.ColdProtectionSelf1,
                SpellId.FireProtectionSelf1,
                SpellId.LightningProtectionSelf1
            }
        )
        {
            for (var level = 1; level <= 7; level++)
            {
                Assert.AreNotEqual(SpellId.Undef, SpellLevelProgression.GetSpellAtLevel(spell, level, true), $"{spell} {level}");
            }
        }
    }

    [TestMethod]
    public void Longshot_GrowsWithDistance()
    {
        Assert.AreEqual(0.0f, SigilTrinketEvent.GetLongshotBonus(4.9f));
        Assert.AreEqual(0.25f, SigilTrinketEvent.GetLongshotBonus(15f), 1e-6f);
        Assert.AreEqual(0.5f, SigilTrinketEvent.GetLongshotBonus(30f), 1e-6f);
        Assert.AreEqual(0.5f, SigilTrinketEvent.GetLongshotBonus(80f), 1e-6f);
    }

    [TestMethod]
    public void Bracing_NeedsMoreThanAFifthOfTheWearersHealth()
    {
        Assert.IsFalse(SigilTrinketEvent.IsBracingHit(60, 300));
        Assert.IsTrue(SigilTrinketEvent.IsBracingHit(61, 300));
    }

    [TestMethod]
    public void Attunement_AnswersElementsOnly()
    {
        Assert.AreEqual(SpellId.AcidProtectionSelf1, SigilTrinketEvent.GetElementalProtection(DamageType.Acid)?.Protection);
        Assert.AreEqual(SpellId.ColdProtectionSelf1, SigilTrinketEvent.GetElementalProtection(DamageType.Cold)?.Protection);
        Assert.AreEqual(SpellId.FireProtectionSelf1, SigilTrinketEvent.GetElementalProtection(DamageType.Slash | DamageType.Fire)?.Protection);
        Assert.AreEqual(SpellId.LightningProtectionSelf1, SigilTrinketEvent.GetElementalProtection(DamageType.Electric)?.Protection);
        Assert.IsNull(SigilTrinketEvent.GetElementalProtection(DamageType.Physical));
        Assert.IsNull(SigilTrinketEvent.GetElementalProtection(DamageType.Nether));
        Assert.IsNull(SigilTrinketEvent.GetElementalProtection(DamageType.Health));
    }

    [TestMethod]
    public void SameSpellInTwoCategories_GetsItsOwnLayer()
    {
        using var rwLock = new ReaderWriterLockSlim();
        var cast = new PropertiesEnchantmentRegistry { SpellId = 49, CasterObjectId = 1, LayerId = 1, Duration = 1800 };
        var registry = new List<PropertiesEnchantmentRegistry> { cast };

        Assert.AreEqual(2, registry.GetFreeLayer(49, 1, rwLock));
        Assert.AreEqual(1, registry.GetFreeLayer(50, 1, rwLock));

        var trinketBuff = new PropertiesEnchantmentRegistry { SpellId = 49, CasterObjectId = 1, LayerId = 2, Duration = 10 };
        registry.Add(trinketBuff);
        Assert.AreEqual(3, registry.GetFreeLayer(49, 1, rwLock));

        // the trinket's buff runs out first, and leaves the ordinary cast alone
        Assert.IsTrue(registry.TryRemoveEnchantment(49, 1, 2, rwLock));
        Assert.AreSame(cast, registry[0]);
        Assert.AreEqual(1, registry.Count);
    }

    [TestMethod]
    public void RollWeightedIndex_NeverPicksAnEmptyList_AndFollowsTheWeights()
    {
        var picks = new int[3];
        for (var i = 0; i < 20000; i++)
        {
            picks[LootGenerationFactory.RollWeightedIndex([1, 0, 3])]++;
        }

        Assert.AreEqual(0, picks[1]);
        Assert.AreEqual(0.25, picks[0] / 20000.0, 0.03);
    }

    private static void AssertMigrates(SigilTrinket trinket, double cooldown, double chance)
    {
        TrinketTinkering.MigratePace(trinket);
        Assert.AreEqual(cooldown, trinket.CooldownDuration.Value, 1e-9);
        Assert.AreEqual(chance, trinket.SigilTrinketTriggerChance.Value, 1e-9);
        Assert.IsFalse(string.IsNullOrEmpty(trinket.Use));
    }

    private static SigilTrinket Compass(int effectId, double cooldown, double chance)
    {
        return WithEffect(SigilTrinketType.Compass, [Skill.Shield, Skill.TwoHandedCombat], effectId, cooldown, chance);
    }

    private static SigilTrinket Scarab(int effectId, double cooldown, double chance)
    {
        var scarab = WithEffect(SigilTrinketType.Scarab, [Skill.WarMagic], effectId, cooldown, chance);
        // as when it loads
        TrinketTinkering.MigrateSharedScarab(scarab);
        return scarab;
    }

    private static SigilTrinket WithEffect(SigilTrinketType type, List<Skill> skills, int effectId, double cooldown, double chance)
    {
        var trinket = CreateTrinket();
        trinket.SigilTrinketType = (int)type;
        trinket.AllowedSpecializedSkills = skills;
        trinket.SigilTrinketEffectId = effectId;
        trinket.CooldownDuration = cooldown;
        trinket.SigilTrinketTriggerChance = chance;
        return trinket;
    }

    [TestMethod]
    public void SharedTrinkets_RollOnceForEachAttack()
    {
        foreach (var isTwoHanded in new[] { false, true })
        {
            foreach (var hasShield in new[] { false, true })
            {
                var twoHanded = SigilTrinketEvent.IsAttackWithSkill(Skill.TwoHandedCombat, isTwoHanded, hasShield, false, false);
                var shield = SigilTrinketEvent.IsAttackWithSkill(Skill.Shield, isTwoHanded, hasShield, false, false);

                Assert.IsFalse(twoHanded && shield);
                Assert.AreEqual(isTwoHanded || hasShield, twoHanded || shield);
            }
        }

        foreach (var isMissile in new[] { false, true })
        {
            foreach (var isDualWield in new[] { false, true })
            {
                var missile = SigilTrinketEvent.IsAttackWithSkill(Skill.Bow, false, false, isMissile, isDualWield);
                var dualWield = SigilTrinketEvent.IsAttackWithSkill(Skill.DualWield, false, false, isMissile, isDualWield);

                Assert.IsFalse(missile && dualWield);
                Assert.AreEqual(isMissile || isDualWield, missile || dualWield);
            }
        }
    }

    [TestMethod]
    public void WearerBuffs_AreCastOnTheWearer()
    {
        Assert.IsTrue(SigilTrinketEvent.IsSelfBuff(SigilTrinketWarMagicEffect.Crushing));
        Assert.IsTrue(SigilTrinketEvent.IsSelfBuff(SigilTrinketLifeWarMagicEffect.Shielding));
        Assert.IsTrue(SigilTrinketEvent.IsSelfBuff(SigilTrinketDualWieldMissileEffect.Assailment));
        Assert.IsTrue(SigilTrinketEvent.IsSelfBuff(SigilTrinketDualWieldMissileEffect.SwiftKiller));
        Assert.IsTrue(SigilTrinketEvent.IsSelfBuff(SigilTrinketPerceptionEffect.Exposure));

        // these share numeric values with the effects above, and go to the trigger spell's target
        foreach (Enum effect in Enum.GetValues(typeof(SigilTrinketLifeMagicEffect)))
        {
            Assert.IsFalse(SigilTrinketEvent.IsSelfBuff(effect), effect.ToString());
        }

        Assert.IsFalse(SigilTrinketEvent.IsSelfBuff(SigilTrinketLifeWarMagicEffect.Duplicate));
        Assert.IsFalse(SigilTrinketEvent.IsSelfBuff(SigilTrinketWarMagicEffect.Detonate));
    }

    [TestMethod]
    public void WeaponLeveledEffects_HaveASpellForEveryWeaponTier()
    {
        Assert.IsTrue(SigilTrinketEvent.IsLeveledByWeapon(SigilTrinketDualWieldMissileEffect.Assailment));
        Assert.IsTrue(SigilTrinketEvent.IsLeveledByWeapon(SigilTrinketDualWieldMissileEffect.SwiftKiller));
        Assert.IsTrue(SigilTrinketEvent.IsLeveledByWeapon(SigilTrinketPerceptionEffect.Exposure));
        Assert.IsFalse(SigilTrinketEvent.IsLeveledByWeapon(SigilTrinketWarMagicEffect.Crushing));

        foreach (
            var spell in new[]
            {
                SpellId.SigilTrinketCriticalDamageBoost,
                SpellId.SigilTrinketCriticalChanceBoost,
                SpellId.SwiftKillerSelf1
            }
        )
        {
            var seen = new HashSet<SpellId>();

            for (var lootTier = 1; lootTier <= 7; lootTier++)
            {
                var level = DamageFormulas.GetWeaponMasterTier(lootTier);
                var atLevel = SpellLevelProgression.GetSpellAtLevel(spell, level, true);

                Assert.AreNotEqual(SpellId.Undef, atLevel);
                Assert.IsTrue(seen.Add(atLevel), $"{spell} is the same at two weapon tiers");
            }
        }
    }

    [TestMethod]
    public void SwiftKillerDuration_IsTenSecondsWhateverTheSpells()
    {
        Assert.AreEqual(10.0, 1800 * SigilTrinketEvent.DurationModFor(1800, SigilTrinketEvent.SwiftKillerDuration), 1e-3);
        Assert.AreEqual(10.0, 10 * SigilTrinketEvent.DurationModFor(10, SigilTrinketEvent.SwiftKillerDuration), 1e-3);
        Assert.AreEqual(1.0f, SigilTrinketEvent.DurationModFor(0, SigilTrinketEvent.SwiftKillerDuration));
    }

    [TestMethod]
    public void LevelUp_ImprovesIntensityAndHealthReservation()
    {
        var intensity = CreateTrinket();
        intensity.SigilTrinketIntensity = 0.5;
        intensity.OnLevelUp();
        Assert.IsTrue(intensity.SigilTrinketIntensity > 0.5);

        var compass = CreateTrinket();
        compass.SigilTrinketHealthReserved = 0.08;
        compass.OnLevelUp();
        Assert.IsTrue(compass.SigilTrinketHealthReserved < 0.08);

        // a trinket without them doesn't gain them
        Assert.IsNull(compass.SigilTrinketIntensity);
        Assert.IsNull(intensity.SigilTrinketHealthReserved);
    }

    private static SigilTrinket CreateTrinket()
    {
        var weenie = new Weenie
        {
            WeenieClassId = 999997,
            ClassName = "sigiltrinkettest",
            WeenieType = WeenieType.SigilTrinket,
            PropertiesInt = new Dictionary<PropertyInt, int>
            {
                [PropertyInt.ItemType] = (int)ItemType.Jewelry,
                [PropertyInt.MaxStructure] = 500,
            },
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "Test Trinket" },
        };

        return new SigilTrinket(weenie, new ObjectGuid(0x80000004));
    }
}
