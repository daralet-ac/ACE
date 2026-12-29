using System.Collections.Generic;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

/// <summary>
/// Armor Padding / Reinforcement / Arcane Weave (ArmorPatch) and the timed weapon treatments (WeaponTreatment)
/// </summary>
[TestClass]
public class ProfessionCraftTests
{
    [TestMethod]
    public void Padding_AddsFivePercentArmor_AndTakesOnePercentPenaltyPerSlot()
    {
        var effect = ArmorPatch.GetEffect(ArmorCraftKind.Padding, baseArmor: 500, baseWard: 40, armorSlots: 2);

        Assert.AreEqual(25, effect.ArmorLevel);
        Assert.AreEqual(0, effect.WardLevel);
        Assert.AreEqual(-0.02, effect.ResourcePenalty, 1e-9);
    }

    [TestMethod]
    public void Reinforcement_AddsFifteenPercentArmor_AndOnePercentPenaltyPerSlot()
    {
        var effect = ArmorPatch.GetEffect(ArmorCraftKind.Reinforcement, baseArmor: 500, baseWard: 40, armorSlots: 1);

        Assert.AreEqual(75, effect.ArmorLevel);
        Assert.AreEqual(0, effect.WardLevel);
        Assert.AreEqual(0.01, effect.ResourcePenalty, 1e-9);
    }

    [TestMethod]
    public void Weave_AddsTenPercentWard_AndNothingElse()
    {
        var effect = ArmorPatch.GetEffect(ArmorCraftKind.Weave, baseArmor: 500, baseWard: 45, armorSlots: 3);

        Assert.AreEqual(0, effect.ArmorLevel);
        Assert.AreEqual(5, effect.WardLevel); // 4.5 rounds up
        Assert.AreEqual(0, effect.ResourcePenalty, 1e-9);
    }

    [TestMethod]
    public void Bonuses_AreNeverLessThanOne()
    {
        Assert.AreEqual(1, ArmorPatch.GetPercentBonus(4, ArmorPatch.PaddingArmorPercent));
        Assert.AreEqual(1, ArmorPatch.GetPercentBonus(2, ArmorPatch.WeaveWardPercent));
    }

    [TestMethod]
    public void PatchesWithoutAKind_ArePadding()
    {
        // the Armor Reinforcements made before the split became Armor Padding
        var patch = CreateItem(WeenieType.ArmorPatch, new Dictionary<PropertyInt, int>());
        Assert.AreEqual(ArmorCraftKind.Padding, ArmorPatch.GetKind(patch));

        patch.SetProperty(PropertyInt.ArmorCraftKind, (int)ArmorCraftKind.Weave);
        Assert.AreEqual(ArmorCraftKind.Weave, ArmorPatch.GetKind(patch));
    }

    [TestMethod]
    public void Padding_CanTakeThePenaltyBelowZero()
    {
        var armor = CreateArmor(armorLevel: 200, wardLevel: 0);
        armor.ArmorSlots = 2;

        ArmorPatch.Apply(armor, ArmorCraftKind.Padding, ArmorPatch.GetEffect(ArmorCraftKind.Padding, armor));

        Assert.AreEqual(-0.02, armor.ArmorResourcePenalty.Value, 1e-9);
        Assert.AreEqual(210, armor.ArmorLevel);
        Assert.IsTrue(armor.ArmorCraftApplied);
        Assert.AreEqual((int)ArmorCraftKind.Padding, armor.GetProperty(PropertyInt.ArmorCraftKind));
    }

    [TestMethod]
    public void RevertingTinkers_KeepsTheCraft()
    {
        var armor = CreateArmor(armorLevel: 200, wardLevel: 40);
        armor.BaseArmor = 200;
        armor.BaseWard = 40;
        armor.ArmorResourcePenalty = 0.04;
        armor.BaseArmorResourcePenalty = 0.04;

        ArmorPatch.Apply(armor, ArmorCraftKind.Weave, ArmorPatch.GetEffect(ArmorCraftKind.Weave, armor));

        // tinkered: more ward, less penalty
        armor.WardLevel += 10;
        armor.ArmorResourcePenalty -= 0.005;
        armor.NumTimesTinkered = 2;

        Salvage.RevertTinkeredStats(armor);

        Assert.AreEqual(44, armor.WardLevel);
        Assert.AreEqual(0.04, armor.ArmorResourcePenalty.Value, 1e-9);

        var padded = CreateArmor(armorLevel: 200, wardLevel: 0);
        padded.BaseArmor = 200;
        padded.ArmorResourcePenalty = 0.04;
        padded.BaseArmorResourcePenalty = 0.04;

        ArmorPatch.Apply(padded, ArmorCraftKind.Padding, ArmorPatch.GetEffect(ArmorCraftKind.Padding, padded));
        padded.ArmorLevel += 40;

        Salvage.RevertTinkeredStats(padded);

        Assert.AreEqual(210, padded.ArmorLevel);
        Assert.AreEqual(0.03, padded.ArmorResourcePenalty.Value, 1e-9);
    }

    [TestMethod]
    public void Stones_MatchTheWeaponsDamageType()
    {
        var sword = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Slash);
        var mace = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Bludgeon);
        var bow = CreateWeapon(WeenieType.MissileLauncher, DamageType.Pierce);
        var dart = CreateWeapon(WeenieType.Missile, DamageType.Pierce);

        Assert.IsNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.SharpeningStone, sword));
        Assert.IsNotNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.SharpeningStone, mace));
        Assert.IsNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.WeightStone, mace));
        Assert.IsNotNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.WeightStone, sword));
        Assert.IsNotNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.SharpeningStone, bow));

        // thrown weapons take stones too
        Assert.IsNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.SharpeningStone, dart));
    }

    [TestMethod]
    [DataRow(Skill.Axe, true, false)]
    [DataRow(Skill.Sword, true, false)]
    [DataRow(Skill.Spear, true, false)]
    [DataRow(Skill.Dagger, true, false)]
    [DataRow(Skill.Mace, false, true)]
    [DataRow(Skill.Staff, false, true)]
    [DataRow(Skill.UnarmedCombat, true, true)]
    [DataRow(Skill.ThrownWeapon, true, true)]
    public void Stones_FitElementalWeaponsByWhatTheyAre(Skill skill, bool sharpens, bool weighs)
    {
        foreach (var element in new[] { DamageType.Fire, DamageType.Cold, DamageType.Acid, DamageType.Electric })
        {
            var weapon = CreateWeapon(skill == Skill.ThrownWeapon ? WeenieType.Missile : WeenieType.MeleeWeapon, element);
            weapon.WeaponSkill = skill;

            Assert.AreEqual(sharpens, WeaponTreatment.GetTargetError(WeaponTreatmentKind.SharpeningStone, weapon) == null);
            Assert.AreEqual(weighs, WeaponTreatment.GetTargetError(WeaponTreatmentKind.WeightStone, weapon) == null);
        }
    }

    [TestMethod]
    public void Stones_GoByThePhysicalDamageAWeaponHas()
    {
        // a spiked club pierces, whatever its skill
        var club = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Pierce);
        club.WeaponSkill = Skill.Mace;

        Assert.IsNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.SharpeningStone, club));
        Assert.IsNotNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.WeightStone, club));
    }

    [TestMethod]
    public void AStoneOnAnElementalWeaponAddsItsDamage()
    {
        var mace = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Fire);
        mace.WeaponSkill = Skill.Mace;

        WeaponTreatment.Apply(mace, WeaponTreatmentKind.WeightStone, ACE.Common.Time.GetUnixTime());

        Assert.AreEqual(WeaponTreatmentKind.WeightStone, WeaponTreatment.GetActiveTreatment(mace).Kind);
        Assert.AreEqual(WeaponTreatment.TreatmentDamageMod, WeaponTreatment.GetPhysicalDamageMod(mace), 1e-6);
    }

    [TestMethod]
    public void QuestWeapons_TakeTreatmentsButNoModifications()
    {
        var sword = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Slash);
        sword.Quest = "TestSwordPickup";

        Assert.IsNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.SharpeningStone, sword));
        Assert.IsNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.SerratedEdge, sword));

        foreach (var kind in new[] { WeaponTreatmentKind.BalancedGrip, WeaponTreatmentKind.WeightedGrip, WeaponTreatmentKind.HonedEdge, WeaponTreatmentKind.TwinSetting })
        {
            StringAssert.Contains(WeaponTreatment.GetTargetError(kind, sword), "quest items");
        }
    }

    [TestMethod]
    public void ArcaneOil_FitsCastersAndProcWeapons()
    {
        var wand = CreateWeapon(WeenieType.Caster, DamageType.Undef);
        var sword = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Slash);

        Assert.IsNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.ArcaneOil, wand));
        Assert.IsNotNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.ArcaneOil, sword));

        sword.SetProperty(PropertyDataId.ProcSpell, 1234);
        Assert.IsNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.ArcaneOil, sword));
    }

    [TestMethod]
    public void Treatments_LastAnHour()
    {
        var sword = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Slash);
        var now = 1_000_000.0;

        Assert.AreEqual(0, WeaponTreatment.GetSecondsRemaining(sword, WeaponTreatmentKind.SharpeningStone, now));

        WeaponTreatment.Apply(sword, WeaponTreatmentKind.SharpeningStone, now);

        Assert.AreEqual(3600, WeaponTreatment.GetSecondsRemaining(sword, WeaponTreatmentKind.SharpeningStone, now));
        Assert.AreEqual(1, WeaponTreatment.GetSecondsRemaining(sword, WeaponTreatmentKind.WeightStone, now + 3599));
        Assert.AreEqual(0, WeaponTreatment.GetSecondsRemaining(sword, WeaponTreatmentKind.SharpeningStone, now + 3600));
        Assert.AreEqual(0, WeaponTreatment.GetSecondsRemaining(sword, WeaponTreatmentKind.ArcaneOil, now));
    }

    [TestMethod]
    public void StoneAndOil_ShareTheTreatmentSlot()
    {
        var sword = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Slash);
        sword.SetProperty(PropertyDataId.ProcSpell, 1234);
        var now = 1_000_000.0;

        WeaponTreatment.Apply(sword, WeaponTreatmentKind.SharpeningStone, now);
        Assert.AreEqual(WeaponTreatmentKind.SharpeningStone, WeaponTreatment.GetActiveTreatment(sword, now).Kind);

        WeaponTreatment.Apply(sword, WeaponTreatmentKind.ArcaneOil, now);
        Assert.AreEqual(0, WeaponTreatment.GetSecondsRemaining(sword, WeaponTreatmentKind.SharpeningStone, now));
        Assert.AreEqual(WeaponTreatmentKind.ArcaneOil, WeaponTreatment.GetActiveTreatment(sword, now).Kind);

        WeaponTreatment.Apply(sword, WeaponTreatmentKind.SharpeningStone, now);
        Assert.AreEqual(0, WeaponTreatment.GetSecondsRemaining(sword, WeaponTreatmentKind.ArcaneOil, now));
    }

    [TestMethod]
    public void ConfirmQuestion_OnlyWhenSomethingIsReplaced()
    {
        var sword = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Slash);
        sword.SetProperty(PropertyDataId.ProcSpell, 1234);
        var stone = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Undef);
        var now = 1_000_000.0;

        Assert.IsNull(WeaponTreatment.GetConfirmQuestion(WeaponTreatmentKind.SharpeningStone, stone, sword, now));
        Assert.IsNull(WeaponTreatment.GetConfirmQuestion(WeaponTreatmentKind.BalancedGrip, stone, sword, now));

        WeaponTreatment.Apply(sword, WeaponTreatmentKind.SharpeningStone, now);
        StringAssert.Contains(WeaponTreatment.GetConfirmQuestion(WeaponTreatmentKind.SharpeningStone, stone, sword, now), "starts its hour again");
        StringAssert.Contains(WeaponTreatment.GetConfirmQuestion(WeaponTreatmentKind.ArcaneOil, stone, sword, now), "replaces it");

        // the modification slot is separate: a stone doesn't make a grip ask
        Assert.IsNull(WeaponTreatment.GetConfirmQuestion(WeaponTreatmentKind.BalancedGrip, stone, sword, now));

        WeaponTreatment.Apply(sword, WeaponTreatmentKind.BalancedGrip, now);
        StringAssert.Contains(WeaponTreatment.GetConfirmQuestion(WeaponTreatmentKind.WeightedGrip, stone, sword, now), "is lost");
    }

    [TestMethod]
    public void ConfirmQuestion_LeavesContinueToTheClient()
    {
        // the client's confirmation dialog adds "Continue?" itself
        var sword = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Slash);
        sword.SetProperty(PropertyDataId.ProcSpell, 1234);
        var stone = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Undef);
        var now = 1_000_000.0;

        WeaponTreatment.Apply(sword, WeaponTreatmentKind.SharpeningStone, now);
        WeaponTreatment.Apply(sword, WeaponTreatmentKind.BalancedGrip, now);

        var questions = new[]
        {
            WeaponTreatment.GetConfirmQuestion(WeaponTreatmentKind.SharpeningStone, stone, sword, now),
            WeaponTreatment.GetConfirmQuestion(WeaponTreatmentKind.ArcaneOil, stone, sword, now),
            WeaponTreatment.GetConfirmQuestion(WeaponTreatmentKind.WeightedGrip, stone, sword, now),
        };

        foreach (var question in questions)
        {
            Assert.IsNotNull(question);
            Assert.IsFalse(question.Contains("Continue?"), question);
        }
    }

    [TestMethod]
    public void ActiveTreatments_RaiseDamageByFivePercent()
    {
        var sword = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Slash);
        var wand = CreateWeapon(WeenieType.Caster, DamageType.Undef);

        Assert.AreEqual(1.0f, WeaponTreatment.GetPhysicalDamageMod(sword));
        Assert.AreEqual(1.0f, WeaponTreatment.GetSpellDamageMod(wand));
        Assert.AreEqual(1.0f, WeaponTreatment.GetPhysicalDamageMod(null));

        WeaponTreatment.Apply(sword, WeaponTreatmentKind.SharpeningStone, ACE.Common.Time.GetUnixTime());
        WeaponTreatment.Apply(wand, WeaponTreatmentKind.ArcaneOil, ACE.Common.Time.GetUnixTime());

        Assert.AreEqual(1.05f, WeaponTreatment.GetPhysicalDamageMod(sword));
        Assert.AreEqual(1.05f, WeaponTreatment.GetSpellDamageMod(wand));
        Assert.AreEqual(1.0f, WeaponTreatment.GetSpellDamageMod(sword));
    }

    [TestMethod]
    public void Grips_FitMeleeThrownAndMissile_LacquerFitsCasters()
    {
        var sword = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Slash);
        var wand = CreateWeapon(WeenieType.Caster, DamageType.Undef);
        var bow = CreateWeapon(WeenieType.MissileLauncher, DamageType.Pierce);
        var dart = CreateWeapon(WeenieType.Missile, DamageType.Pierce);

        Assert.IsNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.BalancedGrip, sword));
        Assert.IsNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.WeightedGrip, sword));
        Assert.IsNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.BalancedGrip, bow));
        Assert.IsNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.WeightedGrip, dart));
        Assert.IsNotNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.WeightedGrip, wand));

        Assert.IsNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.Lacquer, wand));
        Assert.IsNotNull(WeaponTreatment.GetTargetError(WeaponTreatmentKind.Lacquer, sword));
    }

    [TestMethod]
    public void Grips_ArePermanentAndReplaceEachOther()
    {
        var bow = CreateWeapon(WeenieType.MissileLauncher, DamageType.Pierce);
        var now = ACE.Common.Time.GetUnixTime();

        WeaponTreatment.Apply(bow, WeaponTreatmentKind.BalancedGrip, now);
        Assert.AreEqual(1.05f, WeaponTreatment.GetAttackSpeedMod(bow));
        Assert.AreEqual(1.0f, WeaponTreatment.GetPhysicalDamageMod(bow));

        WeaponTreatment.Apply(bow, WeaponTreatmentKind.WeightedGrip, now);
        Assert.AreEqual(WeaponTreatmentKind.WeightedGrip, WeaponTreatment.GetModification(bow));
        Assert.AreEqual(0.90f, WeaponTreatment.GetAttackSpeedMod(bow));
        Assert.AreEqual(1.17f, WeaponTreatment.GetPhysicalDamageMod(bow));
    }

    [TestMethod]
    public void StoneStacksWithGrip_OnlyOnMeleeAndThrown()
    {
        var sword = CreateWeapon(WeenieType.MeleeWeapon, DamageType.Slash);
        var now = ACE.Common.Time.GetUnixTime();

        WeaponTreatment.Apply(sword, WeaponTreatmentKind.WeightedGrip, now);
        WeaponTreatment.Apply(sword, WeaponTreatmentKind.SharpeningStone, now);
        Assert.AreEqual(1.17f * 1.05f, WeaponTreatment.GetPhysicalDamageMod(sword), 1e-6);
        Assert.AreEqual(WeaponTreatmentKind.WeightedGrip, WeaponTreatment.GetModification(sword));
    }

    [TestMethod]
    public void WeightedGrip_IsAboutTheSameDamageOverTimeAsBalanced()
    {
        var weighted = WeaponTreatment.WeightedGripDamageMod * WeaponTreatment.WeightedGripSpeedMod;
        var balanced = WeaponTreatment.BalancedGripSpeedMod;

        Assert.AreEqual(balanced, weighted, 0.01);
    }

    [TestMethod]
    public void Lacquer_LowersManaCost()
    {
        var wand = CreateWeapon(WeenieType.Caster, DamageType.Undef);

        Assert.AreEqual(1.0f, WeaponTreatment.GetManaCostMod(wand));
        Assert.AreEqual(1.0f, WeaponTreatment.GetManaCostMod(null));

        WeaponTreatment.Apply(wand, WeaponTreatmentKind.Lacquer, ACE.Common.Time.GetUnixTime());

        Assert.AreEqual(0.95f, WeaponTreatment.GetManaCostMod(wand));
        Assert.AreEqual(1.0f, WeaponTreatment.GetSpellDamageMod(wand));
    }

    private static WorldObject CreateArmor(int armorLevel, int wardLevel)
    {
        var ints = new Dictionary<PropertyInt, int>
        {
            [PropertyInt.ItemType] = (int)ItemType.Armor,
            [PropertyInt.ArmorLevel] = armorLevel,
        };

        if (wardLevel > 0)
        {
            ints[PropertyInt.WardLevel] = wardLevel;
        }

        return CreateItem(WeenieType.Clothing, ints);
    }

    private static WorldObject CreateWeapon(WeenieType weenieType, DamageType damageType)
    {
        return CreateItem(weenieType, new Dictionary<PropertyInt, int> { [PropertyInt.DamageType] = (int)damageType });
    }

    private static WorldObject CreateItem(WeenieType weenieType, Dictionary<PropertyInt, int> ints)
    {
        var weenie = new Weenie
        {
            WeenieClassId = 999999,
            ClassName = "professioncrafttest",
            WeenieType = weenieType,
            PropertiesInt = ints,
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "Test Item" },
        };

        return new GenericObject(weenie, new ObjectGuid(0x80000001));
    }
}
