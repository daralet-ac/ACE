using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Factories;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class AtlanWeaponTests
{
    private const int Rolls = 300;
    private const uint Shivering = 6321;
    private const uint Smoldering = 6320;

    private static readonly AtlanGrade[] Grades = [AtlanGrade.Fine, AtlanGrade.Superior, AtlanGrade.Peerless];

    [TestMethod]
    [DataRow(AtlanGrade.Fine, 0.85, 0.90)]
    [DataRow(AtlanGrade.Superior, 0.90, 0.95)]
    [DataRow(AtlanGrade.Peerless, 0.95, 1.0)]
    public void Damage_StaysInItsGradesPartOfTheBestRoll(AtlanGrade grade, double low, double high)
    {
        var best = LootGenerationFactory.GetMeleeDamageRollRange(CreateSword(grade), 5).Maximum;

        for (var i = 0; i < Rolls; i++)
        {
            var sword = Rolled(CreateSword(grade));

            Assert.IsTrue(sword.BaseDamage >= best * low - 1 && sword.BaseDamage <= best * high + 1, $"{sword.BaseDamage} of {best}");
            Assert.AreEqual(4, sword.QuestItemTinks);
            Assert.IsTrue(sword.Damage > sword.BaseDamage, "the baked-in tinks");
        }
    }

    [TestMethod]
    [DataRow(AtlanGrade.Fine, 0.85, 0.90)]
    [DataRow(AtlanGrade.Superior, 0.90, 0.95)]
    [DataRow(AtlanGrade.Peerless, 0.95, 1.0)]
    public void WandDamage_StaysInItsGradesPartOfTheBestRoll(AtlanGrade grade, double low, double high)
    {
        var (minimum, maximum) = QuestItemMutation.GetCasterDamageModRange(5);
        Assert.IsTrue(maximum * 0.85 > (minimum + maximum) / 2, "no grade starts lower than it used to");

        for (var i = 0; i < Rolls; i++)
        {
            AssertBetween(maximum * low, maximum * high, Rolled(CreateWand(grade)).BaseElementalDamageMod);
        }
    }

    [TestMethod]
    [DataRow(AtlanGrade.Fine, 0.2125, 0.225)]
    [DataRow(AtlanGrade.Superior, 0.225, 0.2375)]
    [DataRow(AtlanGrade.Peerless, 0.2375, 0.25)]
    public void AttackAndDefenses_StayInTheirGrade(AtlanGrade grade, double low, double high)
    {
        for (var i = 0; i < Rolls; i++)
        {
            var sword = Rolled(CreateSword(grade));

            AssertBetween(1 + low, 1 + high, sword.WeaponOffense);
            AssertBetween(1 + low, 1 + high, sword.WeaponPhysicalDefense);
            AssertBetween(1 + low, 1 + high, sword.WeaponMagicalDefense);

            var wand = Rolled(CreateWand(grade));
            AssertBetween(low, high, wand.WeaponWarMagicMod);
            Assert.IsNull(wand.WeaponOffense);
        }
    }

    [TestMethod]
    [DataRow(AtlanGrade.Fine, 0.168, 0.172, 0.1275, 0.135, 0.17, 0.18, 1.68, 1.72)]
    [DataRow(AtlanGrade.Superior, 0.172, 0.176, 0.135, 0.1425, 0.18, 0.19, 1.72, 1.76)]
    [DataRow(AtlanGrade.Peerless, 0.176, 0.18, 0.1425, 0.15, 0.19, 0.20, 1.76, 1.8)]
    public void EachType_GetsLootsSpecialPropertyInItsGrade(
        AtlanGrade grade, double critLow, double critHigh, double staminaLow, double staminaHigh, double armorLow, double armorHigh, double multiplierLow, double multiplierHigh)
    {
        for (var i = 0; i < Rolls; i++)
        {
            AssertBetween(staminaLow, staminaHigh, Rolled(CreateSword(grade)).StaminaCostReductionMod);
            AssertBetween(critLow, critHigh, Rolled(CreateMelee(grade, Skill.Axe, LootTables.WeaponSubtype.AxeMedium)).CriticalFrequency);
            AssertBetween(critLow, critHigh, Rolled(CreateThrownDagger(grade)).CriticalFrequency);
            AssertBetween(critLow, critHigh, Rolled(CreateLauncher(grade, Skill.Bow, LootTables.WeaponSubtype.BowLarge)).CriticalFrequency);
            AssertBetween(1 - armorHigh, 1 - armorLow, Rolled(CreateMelee(grade, Skill.Spear, LootTables.WeaponSubtype.SpearMedium)).IgnoreArmor);
            AssertBetween(1 - armorHigh, 1 - armorLow, Rolled(CreateLauncher(grade, Skill.Crossbow, LootTables.WeaponSubtype.CrossbowLarge)).IgnoreArmor);
            AssertBetween(multiplierLow, multiplierHigh, Rolled(CreateLauncher(grade, Skill.ThrownWeapon, LootTables.WeaponSubtype.AtlatlLarge)).GetProperty(PropertyFloat.CriticalMultiplier));
            AssertBetween(multiplierLow, multiplierHigh, Rolled(CreateWand(grade)).GetProperty(PropertyFloat.CriticalMultiplier));
        }
    }

    [TestMethod]
    public void ABetterGradeAlwaysRollsMoreDamage()
    {
        var weapons = new Func<AtlanGrade, double>[]
        {
            grade => Rolled(CreateSword(grade)).BaseDamage.Value,
            grade => Rolled(CreateThrownDagger(grade)).BaseDamage.Value,
            grade => Rolled(CreateLauncher(grade, Skill.Bow, LootTables.WeaponSubtype.BowLarge)).BaseDamageMod.Value,
            grade => Rolled(CreateWand(grade)).BaseElementalDamageMod.Value,
        };

        foreach (var roll in weapons)
        {
            var spreads = Grades.Select(grade => Enumerable.Range(0, Rolls).Select(_ => roll(grade)).ToList()).ToList();

            Assert.IsTrue(spreads[0].Max() <= spreads[1].Min(), "Superior beats Fine");
            Assert.IsTrue(spreads[1].Max() <= spreads[2].Min(), "Peerless beats Superior");
        }
    }

    [TestMethod]
    public void WithoutAStone_TheBoltAndSpellcraftStayHidden()
    {
        var sword = Rolled(CreateSword(AtlanGrade.Superior));

        Assert.IsNull(sword.ProcSpell);
        Assert.IsNull(sword.ProcSpellRate);
        Assert.IsNull(sword.ItemSpellcraft);
        Assert.IsNull(sword.ResistanceModifier);
        Assert.IsFalse(sword.Biota.HasKnownSpell(sword.BiotaDatabaseLock));
        Assert.IsFalse(LootGenerationFactory.GetQuestItemRollRanges(sword, null).Any(range => range.Stat is "Spellcraft" or "Cast on Strike Chance"));

        var chanceHigh = LootGenerationFactory.GetProcSpellRateRange(sword).max;
        AssertBetween(chanceHigh * 0.90, chanceHigh * 0.95, sword.GetProperty(PropertyFloat.AtlanBoltChance));
        AssertBetween(450, 475, sword.GetProperty(PropertyInt.AtlanSpellcraft));
    }

    [TestMethod]
    [DataRow(6318u, "Sparking", DamageType.Electric, SpellId.LightningBolt5)]
    [DataRow(6319u, "Stinging", DamageType.Acid, SpellId.AcidStream5)]
    [DataRow(6320u, "Smoldering", DamageType.Fire, SpellId.FlameBolt5)]
    [DataRow(6321u, "Shivering", DamageType.Cold, SpellId.FrostBolt5)]
    public void AStone_GivesItsElementBoltAndCantrips(uint wcid, string name, DamageType element, SpellId bolt)
    {
        var sword = Rolled(CreateSword(AtlanGrade.Superior));
        AtlanWeapon.ApplyStone(sword, wcid, AtlanWeapon.MinorStones[wcid]);

        Assert.AreEqual($"Superior {name} Atlan Sword", sword.Name);
        Assert.AreEqual(element, sword.W_DamageType);
        Assert.AreEqual(element, sword.ResistanceModifierType);
        Assert.AreEqual(0.27, sword.ResistanceModifier);
        Assert.AreEqual((uint)bolt, sword.ProcSpell);
        Assert.AreEqual(sword.GetProperty(PropertyFloat.AtlanBoltChance), sword.ProcSpellRate);
        Assert.AreEqual(sword.GetProperty(PropertyInt.AtlanSpellcraft), sword.ItemSpellcraft);

        CollectionAssert.AreEquivalent(
            new[] { (int)SpellId.CANTRIPBLOODTHIRST1, (int)SpellId.CANTRIPHEARTTHIRST1, (int)SpellId.CANTRIPDEFENDER1, (int)SpellId.CANTRIPSWIFTHUNTER1 },
            sword.Biota.GetKnownSpellsIds(sword.BiotaDatabaseLock)
        );
    }

    [TestMethod]
    public void AWand_GetsTheCantripsThatHelpSpells()
    {
        var wand = Rolled(CreateWand(AtlanGrade.Fine));
        AtlanWeapon.ApplyStone(wand, Shivering, AtlanWeapon.MinorStones[Shivering]);

        CollectionAssert.AreEquivalent(
            new[] { (int)SpellId.CantripSpiritThirst1, (int)SpellId.CantripHermeticLink1, (int)SpellId.CANTRIPDEFENDER1 },
            wand.Biota.GetKnownSpellsIds(wand.BiotaDatabaseLock)
        );
    }

    [TestMethod]
    public void ChangingStones_NeverChangesARoll()
    {
        var weenie = CreateSwordWeenie(AtlanGrade.Peerless);
        var sword = Rolled(new GenericObject(weenie, new ObjectGuid(0x80000001)));
        var plain = Snapshot(sword);

        AtlanWeapon.ApplyStone(sword, Shivering, AtlanWeapon.MinorStones[Shivering]);
        var chance = sword.ProcSpellRate;
        var spellcraft = sword.ItemSpellcraft;

        for (var i = 0; i < 20; i++)
        {
            AtlanWeapon.RemoveStone(sword, weenie);
            CollectionAssert.AreEqual(plain, Snapshot(sword), "back to how the forge made it");

            var stone = i % 2 == 0 ? Smoldering : Shivering;
            AtlanWeapon.ApplyStone(sword, stone, AtlanWeapon.MinorStones[stone]);
            Assert.AreEqual(chance, sword.ProcSpellRate);
            Assert.AreEqual(spellcraft, sword.ItemSpellcraft);
        }
    }

    [TestMethod]
    public void AWeaponHoldsOneStone_AndTheToolNeedsOne()
    {
        var sword = Rolled(CreateSword(AtlanGrade.Fine));
        var stone = CreateTool(Shivering);
        var tool = CreateTool(AtlanWeapon.StoneToolWcid);

        Assert.IsNull(AtlanWeapon.GetRefusal(stone, sword));
        Assert.IsNotNull(AtlanWeapon.GetRefusal(tool, sword));

        AtlanWeapon.ApplyStone(sword, Shivering, AtlanWeapon.MinorStones[Shivering]);

        Assert.IsNotNull(AtlanWeapon.GetRefusal(stone, sword));
        Assert.IsNull(AtlanWeapon.GetRefusal(tool, sword));
    }

    [TestMethod]
    public void ARolledAtlanWeaponIsStillQuestGear()
    {
        var sword = Rolled(CreateSword(AtlanGrade.Fine));

        Assert.IsFalse(sword.MutableQuestItem);
        Assert.IsTrue(Destabilizer.IsQuestItem(sword), "so Destabilizers, infusions and weapon modifications refuse it");
    }

    [TestMethod]
    public void OnlyAnEmptyAtlanWeaponIsOutOfMana()
    {
        var sword = Rolled(CreateSword(AtlanGrade.Fine));
        Assert.IsTrue(sword.SpecialPropertiesRequireMana);
        Assert.IsFalse(AtlanWeapon.IsOutOfMana(sword));

        sword.ItemCurMana = 0;
        Assert.IsTrue(AtlanWeapon.IsOutOfMana(sword));

        // refilled in the hand: nothing works until it is wielded again
        AtlanWeapon.ApplyStone(sword, Shivering, AtlanWeapon.MinorStones[Shivering]);
        sword.CurrentWieldedLocation = EquipMask.MeleeWeapon;
        sword.ItemCurMana = 4000;
        Assert.IsTrue(AtlanWeapon.IsOutOfMana(sword));
        sword.OnSpellsActivated();
        Assert.IsFalse(AtlanWeapon.IsOutOfMana(sword));

        var other = CreateSword(AtlanGrade.None);
        other.ItemCurMana = 0;
        Assert.IsFalse(AtlanWeapon.IsOutOfMana(other));
        Assert.IsFalse(AtlanWeapon.IsOutOfMana(null));
    }

    [TestMethod]
    public void ABolt_CostsLessForAWielderWhoCastsItMoreOften()
    {
        Assert.AreEqual(10, AtlanGrades.GetBoltManaCost(1), 1e-9);
        Assert.AreEqual(5, AtlanGrades.GetBoltManaCost(2), 1e-9);
        Assert.AreEqual(2.5, AtlanGrades.GetBoltManaCost(4), 1e-9);
    }

    [TestMethod]
    public void AppraisalShowsTheGradesRanges()
    {
        foreach (var grade in Grades)
        {
            foreach (var weapon in new[] { CreateSword(grade), CreateWand(grade), CreateThrownDagger(grade), CreateLauncher(grade, Skill.Bow, LootTables.WeaponSubtype.BowLarge) })
            {
                Assert.IsTrue(LootGenerationFactory.GetQuestItemRollRanges(weapon, null).All(range => range.Quality == null && range.Low < range.High));

                Rolled(weapon);
                AtlanWeapon.ApplyStone(weapon, Shivering, AtlanWeapon.MinorStones[Shivering]);
                var ranges = LootGenerationFactory.GetQuestItemRollRanges(weapon, null);

                Assert.AreEqual(7, ranges.Count);
                Assert.IsTrue(ranges.All(range => range.Quality is >= 0 and <= 1 && range.Low < range.High));

                var damage = weapon.Damage ?? ((weapon.DamageMod ?? weapon.ElementalDamageMod) - 1) * 100;
                AssertBetween(ranges[0].Low, ranges[0].High, damage);
            }
        }
    }

    [TestMethod]
    public void AThrownWeaponFliesWithItsStonesLook()
    {
        var dagger = CreateThrownDagger(AtlanGrade.Fine);
        var projectile = CreateThrownDagger(AtlanGrade.Fine);
        dagger.SetProperty(PropertyDataId.Setup, 0x02000779);

        AtlanWeapon.CopyLookToProjectile(dagger, projectile);
        Assert.IsNull(projectile.GetProperty(PropertyDataId.Setup), "nothing to copy without a stone");

        dagger.SetProperty(PropertyInt.AtlanStone, (int)Shivering);
        AtlanWeapon.CopyLookToProjectile(dagger, projectile);
        Assert.AreEqual(0x02000779u, projectile.GetProperty(PropertyDataId.Setup));
    }

    /// <summary>
    /// A weapon rolled in the first ranges, halfway up its grade, lands halfway up the new one, once
    /// </summary>
    [TestMethod]
    [DataRow(AtlanGrade.Fine, 0.80, 0.175, 0.07, 340, 0.875)]
    [DataRow(AtlanGrade.Superior, 0.90, 0.215, 0.11, 420, 0.925)]
    [DataRow(AtlanGrade.Peerless, 0.975, 0.24, 0.14, 480, 0.975)]
    public void AnOldWeaponKeepsItsPlaceInItsGrade(AtlanGrade grade, double damage, double mod, double stamina, int spellcraft, double share)
    {
        var sword = Rolled(CreateSword(grade));
        var best = LootGenerationFactory.GetMeleeDamageRollRange(sword, 5).Maximum;
        AtlanWeapon.ApplyStone(sword, Shivering, AtlanWeapon.MinorStones[Shivering]);

        sword.RemoveProperty(PropertyInt.AtlanRollVersion);
        sword.BaseDamage = (int)Math.Round(best * damage);
        sword.QuestItemRollQuality = 0.5;
        sword.WeaponOffense = 1 + mod;
        sword.StaminaCostReductionMod = stamina;
        sword.SetProperty(PropertyInt.AtlanSpellcraft, spellcraft);
        sword.ResistanceModifier = 0.01;

        Assert.IsTrue(LootGenerationFactory.UpgradeAtlanWeaponRolls(sword));
        AssertBetween(best * share - 1, best * share + 1, sword.BaseDamage);
        Assert.IsTrue(sword.Damage > sword.BaseDamage, "the baked-in tinks are back");
        Assert.AreEqual(4, sword.QuestItemTinks);
        AssertBetween(1 + 0.25 * share, 1 + 0.25 * share, sword.WeaponOffense);
        AssertBetween(0.15 * share, 0.15 * share, sword.StaminaCostReductionMod);
        Assert.AreEqual((int)Math.Round(500 * share), sword.ItemSpellcraft.Value, 1);
        Assert.AreEqual(AtlanGrades.GetElementalCleaving(grade), sword.ResistanceModifier.Value, 1e-9);

        var after = Snapshot(sword);
        Assert.IsFalse(LootGenerationFactory.UpgradeAtlanWeaponRolls(sword));
        CollectionAssert.AreEqual(after, Snapshot(sword));
    }

    [TestMethod]
    public void TheUpgradeNeverLowersAStatAndLeavesOthersAlone()
    {
        foreach (var grade in Grades)
        {
            foreach (var create in new Func<AtlanGrade, WorldObject>[] { CreateSword, CreateThrownDagger, CreateWand, g => CreateLauncher(g, Skill.Bow, LootTables.WeaponSubtype.BowLarge), g => CreateMelee(g, Skill.Spear, LootTables.WeaponSubtype.SpearMedium) })
            {
                for (var i = 0; i < 50; i++)
                {
                    var weapon = Rolled(create(grade));
                    var before = (weapon.Damage, weapon.DamageMod, weapon.ElementalDamageMod, weapon.WeaponOffense, weapon.CriticalFrequency, weapon.IgnoreArmor);
                    weapon.RemoveProperty(PropertyInt.AtlanRollVersion);

                    Assert.IsTrue(LootGenerationFactory.UpgradeAtlanWeaponRolls(weapon));
                    Assert.IsTrue((weapon.Damage ?? 0) >= (before.Damage ?? 0));
                    Assert.IsTrue((weapon.DamageMod ?? 0) >= (before.DamageMod ?? 0) - 1e-9);
                    Assert.IsTrue((weapon.ElementalDamageMod ?? 0) >= (before.ElementalDamageMod ?? 0) - 1e-9);
                    Assert.IsTrue((weapon.WeaponOffense ?? 0) >= (before.WeaponOffense ?? 0) - 1e-9);
                    Assert.IsTrue((weapon.CriticalFrequency ?? 0) >= (before.CriticalFrequency ?? 0) - 1e-9);
                    Assert.IsTrue((weapon.IgnoreArmor ?? 0) <= (before.IgnoreArmor ?? 0) + 1e-9);
                }
            }
        }

        Assert.IsFalse(LootGenerationFactory.UpgradeAtlanWeaponRolls(CreateSword(AtlanGrade.Fine)), "not rolled yet");
        Assert.IsFalse(LootGenerationFactory.UpgradeAtlanWeaponRolls(Rolled(CreateSword(AtlanGrade.None))), "not an Atlan weapon");
    }

    private static void AssertBetween(double low, double high, double? value)
    {
        Assert.IsTrue(value >= low - 1e-6 && value <= high + 1e-6, $"{value} isn't between {low} and {high}");
    }

    private static List<string> Snapshot(WorldObject wo)
    {
        var properties = new List<string> { wo.Name };
        properties.AddRange(wo.GetAllPropertyInt().OrderBy(p => p.Key).Select(p => $"{p.Key} {p.Value}"));
        properties.AddRange(wo.GetAllPropertyFloat().OrderBy(p => p.Key).Select(p => $"{p.Key} {p.Value:R}"));
        properties.AddRange(wo.GetAllPropertyBools().OrderBy(p => p.Key).Select(p => $"{p.Key} {p.Value}"));
        properties.AddRange(wo.GetAllPropertyDataId().OrderBy(p => p.Key).Select(p => $"{p.Key} {p.Value}"));
        properties.AddRange(wo.Biota.GetKnownSpellsIds(wo.BiotaDatabaseLock).Select(id => $"spell {id}"));
        return properties;
    }

    private static WorldObject Rolled(WorldObject wo)
    {
        LootGenerationFactory.MutateQuestItem(wo);
        return wo;
    }

    private static WorldObject CreateSword(AtlanGrade grade) => new GenericObject(CreateSwordWeenie(grade), new ObjectGuid(0x80000001));

    private static Weenie CreateSwordWeenie(AtlanGrade grade) =>
        CreateWeenie(grade, "Sword", WeenieType.MeleeWeapon, ItemType.MeleeWeapon, Skill.Sword, LootTables.WeaponSubtype.SwordMedium);

    private static WorldObject CreateMelee(AtlanGrade grade, Skill skill, LootTables.WeaponSubtype subtype) =>
        new GenericObject(CreateWeenie(grade, "Weapon", WeenieType.MeleeWeapon, ItemType.MeleeWeapon, skill, subtype), new ObjectGuid(0x80000001));

    private static WorldObject CreateThrownDagger(AtlanGrade grade) =>
        new GenericObject(
            CreateWeenie(grade, "Throwing Dagger", WeenieType.Missile, ItemType.MissileWeapon, Skill.ThrownWeapon, LootTables.WeaponSubtype.ThrownDagger),
            new ObjectGuid(0x80000001)
        );

    private static WorldObject CreateLauncher(AtlanGrade grade, Skill skill, LootTables.WeaponSubtype subtype) =>
        new GenericObject(CreateWeenie(grade, "Bow", WeenieType.MissileLauncher, ItemType.MissileWeapon, skill, subtype), new ObjectGuid(0x80000001));

    private static WorldObject CreateWand(AtlanGrade grade) =>
        new GenericObject(CreateWeenie(grade, "Wand", WeenieType.Caster, ItemType.Caster, Skill.WarMagic, LootTables.WeaponSubtype.Caster), new ObjectGuid(0x80000001));

    private static WorldObject CreateTool(uint wcid)
    {
        var weenie = CreateSwordWeenie(AtlanGrade.None);
        weenie.WeenieClassId = wcid;
        return new GenericObject(weenie, new ObjectGuid(0x80000002));
    }

    private static Weenie CreateWeenie(AtlanGrade grade, string type, WeenieType weenieType, ItemType itemType, Skill skill, LootTables.WeaponSubtype subtype)
    {
        var weenie = new Weenie
        {
            WeenieClassId = 999999,
            ClassName = "atlantest",
            WeenieType = weenieType,
            PropertiesInt = new Dictionary<PropertyInt, int>
            {
                [PropertyInt.ItemType] = (int)itemType,
                [PropertyInt.WeaponSkill] = (int)skill,
                [PropertyInt.WeaponSubtype] = (int)subtype,
                [PropertyInt.WeaponTime] = 40,
                [PropertyInt.AttackType] = (int)AttackType.Slash,
                [PropertyInt.WieldRequirements] = (int)WieldRequirement.RawAttrib,
                [PropertyInt.WieldDifficulty] = 230,
                [PropertyInt.ItemMaxMana] = 4000,
                [PropertyInt.ItemCurMana] = 4000,
            },
            PropertiesFloat = new Dictionary<PropertyFloat, double> { [PropertyFloat.DamageVariance] = 0.5 },
            PropertiesBool = new Dictionary<PropertyBool, bool> { [PropertyBool.MutableQuestItem] = true },
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = $"{grade} Atlan {type}" },
        };

        if (grade != AtlanGrade.None)
        {
            weenie.PropertiesInt[PropertyInt.AtlanGrade] = (int)grade;
        }

        switch (weenieType)
        {
            case WeenieType.Caster:
                weenie.PropertiesInt[PropertyInt.WieldSkillType2] = (int)Skill.WarMagic;
                weenie.PropertiesFloat[PropertyFloat.ElementalDamageMod] = 1;
                weenie.PropertiesFloat[PropertyFloat.WeaponRestorationSpellsMod] = 1;
                break;
            case WeenieType.MissileLauncher:
                weenie.PropertiesFloat[PropertyFloat.DamageMod] = 1;
                break;
            default:
                weenie.PropertiesInt[PropertyInt.Damage] = 1;
                weenie.PropertiesInt[PropertyInt.DamageType] = (int)DamageType.SlashPierce;
                break;
        }

        return weenie;
    }
}
