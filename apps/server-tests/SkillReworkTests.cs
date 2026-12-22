using System.Collections.Generic;
using System.Linq;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class SkillReworkTests
{
    [TestMethod]
    public void Lockpick_KeepsThieverysSkillId()
    {
        // characters, the dat SkillTable and Sigil Puzzle Boxes store the skill by id
        Assert.AreEqual(23, (int)Skill.Lockpick);
        Assert.AreEqual("Lockpick", Skill.Lockpick.ToSentence());
        Assert.AreEqual(SkillRework.OldTreacheryAllowedSkills, ((int)Skill.Lockpick).ToString());
        Assert.IsTrue(SkillHelper.ValidSkills.Contains(Skill.Lockpick));
    }

    [TestMethod]
    public void OldCreditsSpent_AreWhatCharactersPaidBeforeTheRework()
    {
        Assert.AreEqual(8, SkillRework.GetOldCreditsSpent(Skill.Lockpick, SkillAdvancementClass.Trained));
        Assert.AreEqual(16, SkillRework.GetOldCreditsSpent(Skill.Lockpick, SkillAdvancementClass.Specialized));
        Assert.AreEqual(6, SkillRework.GetOldCreditsSpent(Skill.Perception, SkillAdvancementClass.Trained));
        Assert.AreEqual(12, SkillRework.GetOldCreditsSpent(Skill.Perception, SkillAdvancementClass.Specialized));
        Assert.AreEqual(6, SkillRework.GetOldCreditsSpent(Skill.Deception, SkillAdvancementClass.Trained));
        Assert.AreEqual(12, SkillRework.GetOldCreditsSpent(Skill.Deception, SkillAdvancementClass.Specialized));

        Assert.AreEqual(0, SkillRework.GetOldCreditsSpent(Skill.Deception, SkillAdvancementClass.Untrained));
        Assert.AreEqual(0, SkillRework.GetOldCreditsSpent(Skill.Healing, SkillAdvancementClass.Trained));
    }

    [TestMethod]
    public void ResetSkills_AreTheThreeReworkedSkills()
    {
        CollectionAssert.AreEquivalent(
            new[] { Skill.Lockpick, Skill.Perception, Skill.Deception },
            SkillRework.ResetSkills.ToArray()
        );
    }

    [TestMethod]
    public void ThieveryMod_IsAddedToDeception()
    {
        Assert.AreEqual(0.05, SkillRework.MergeThieveryIntoDeception(null, 0.05)!.Value, 1e-9);
        Assert.AreEqual(0.07, SkillRework.MergeThieveryIntoDeception(0.02, 0.05)!.Value, 1e-9);

        // nothing to add: the Deception mod is left as it was
        Assert.AreEqual(0.02, SkillRework.MergeThieveryIntoDeception(0.02, null)!.Value, 1e-9);
        Assert.AreEqual(0.02, SkillRework.MergeThieveryIntoDeception(0.02, 0)!.Value, 1e-9);
        Assert.IsNull(SkillRework.MergeThieveryIntoDeception(null, null));
        Assert.IsNull(SkillRework.MergeThieveryIntoDeception(null, 0));
    }

    [TestMethod]
    public void Treachery_IsADeceptionEffect_ThatDoesNotCollideWithAvoidance()
    {
        Assert.AreEqual(0, (int)SigilTrinketDeceptionEffect.Avoidance);
        Assert.AreEqual(1, (int)SigilTrinketDeceptionEffect.Treachery);
        Assert.AreEqual(1, SigilTrinket.MaxDeceptionEffectId);
        Assert.AreEqual("Treachery", SigilTrinket.GetEffectName(Skill.Deception, (int)SigilTrinketDeceptionEffect.Treachery));
        Assert.AreEqual("Exposure", SigilTrinket.GetEffectName(Skill.Perception, (int)SigilTrinketPerceptionEffect.Exposure));
    }

    [TestMethod]
    public void TreacheryPuzzleBox_BecomesGoggles()
    {
        // made before the skill rework: a Thievery trinket with effect 0
        var trinket = CreateTrinket(SkillRework.OldTreacheryAllowedSkills, SkillRework.OldTreacheryEffectId);

        Assert.AreEqual("Sigil Goggles of Treachery", trinket.Name);
        Assert.AreEqual((int)SigilTrinketType.Goggles, trinket.GetProperty(PropertyInt.SigilTrinketType));
        Assert.AreEqual((int)SigilTrinketDeceptionEffect.Treachery, trinket.GetProperty(PropertyInt.SigilTrinketEffectId));
        Assert.IsNull(trinket.GetProperty(PropertyFloat.SigilTrinketHealthReserved));
        Assert.AreEqual(0.08, trinket.GetProperty(PropertyFloat.SigilTrinketManaReserved)!.Value, 1e-9);

        // made after it
        trinket = CreateTrinket(((int)Skill.Deception).ToString(), (int)SigilTrinketDeceptionEffect.Treachery);
        Assert.AreEqual((int)SigilTrinketType.Goggles, trinket.GetProperty(PropertyInt.SigilTrinketType));

        // any other Puzzle Box stays one
        trinket = CreateTrinket("49,47", 0);
        Assert.AreEqual((int)SigilTrinketType.PuzzleBox, trinket.GetProperty(PropertyInt.SigilTrinketType));
        Assert.AreEqual(0.04, trinket.GetProperty(PropertyFloat.SigilTrinketHealthReserved)!.Value, 1e-9);
    }

    private static WorldObject CreateTrinket(string allowedSkills, int effectId)
    {
        var weenie = new Weenie
        {
            WeenieClassId = 1050256,
            ClassName = "treacherytest",
            WeenieType = WeenieType.SigilTrinket,
            PropertiesInt = new Dictionary<PropertyInt, int>
            {
                [PropertyInt.SigilTrinketType] = (int)SigilTrinketType.PuzzleBox,
                [PropertyInt.SigilTrinketEffectId] = effectId,
            },
            PropertiesFloat = new Dictionary<PropertyFloat, double> { [PropertyFloat.SigilTrinketHealthReserved] = 0.04 },
            PropertiesString = new Dictionary<PropertyString, string>
            {
                [PropertyString.Name] = "Sigil Puzzle Box of Treachery",
                [PropertyString.SigilTrinketAllowedSpecializedSkills] = allowedSkills,
            },
        };

        return new GenericObject(weenie, new ObjectGuid(0x80000003));
    }

    [TestMethod]
    public void PerceptionHitBonus_IsDoubledWhenSpecialized()
    {
        var trained = PerceptionHitBonus.ForAdvancementClass(SkillAdvancementClass.Trained);
        Assert.AreEqual(0.025f, trained.Penetration, 1e-6f);
        Assert.AreEqual(0.01f, trained.CritChance, 1e-6f);
        Assert.AreEqual(0.10f, trained.CritDamage, 1e-6f);

        var specialized = PerceptionHitBonus.ForAdvancementClass(SkillAdvancementClass.Specialized);
        Assert.AreEqual(0.05f, specialized.Penetration, 1e-6f);
        Assert.AreEqual(0.02f, specialized.CritChance, 1e-6f);
        Assert.AreEqual(0.20f, specialized.CritDamage, 1e-6f);

        Assert.IsFalse(PerceptionHitBonus.ForAdvancementClass(SkillAdvancementClass.Untrained).IsActive);
        Assert.IsFalse(PerceptionHitBonus.None.IsActive);
    }

    [TestMethod]
    public void PerceptionCriticalDefense_IsCappedAtTenPercent()
    {
        var max = PerceptionHitBonus.SpecializedCriticalDefenseMaxChance;

        Assert.AreEqual(0.10f, SkillCheck.GetSkillRatioChance(400, 200, max), 1e-6f);
        Assert.AreEqual(0.10f, SkillCheck.GetSkillRatioChance(200, 200, max), 1e-6f);
        Assert.AreEqual(0.05f, SkillCheck.GetSkillRatioChance(100, 200, max), 1e-6f);
    }

    [TestMethod]
    public void StealthCoordinationBonus_IsOnePercentPerTwentyCoordination()
    {
        Assert.AreEqual(0.01f, 20 * Creature.StealthCoordinationBonusPerPoint, 1e-6f);
    }
}
