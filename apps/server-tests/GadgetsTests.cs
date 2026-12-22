using System.Linq;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Factories.Tables;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

/// <summary>
/// Gearcrafting gadgets (Gadgets, PropertyInt.GadgetKind)
/// </summary>
[TestClass]
public class GadgetsTests
{
    [TestMethod]
    public void GadgetKind_IsPropertyInt555()
    {
        Assert.AreEqual(555, (int)PropertyInt.GadgetKind);
        Assert.AreEqual(554, (int)PropertyInt.SigilTrinketImbue);
    }

    [TestMethod]
    public void HornAndMedals_AreFellowshipGadgets_LensAndMaskAreNot()
    {
        Assert.IsTrue(Gadgets.IsFellowshipGadget(GadgetKind.HornOfLeadership));
        Assert.IsTrue(Gadgets.IsFellowshipGadget(GadgetKind.MedalOfVigor));
        Assert.IsTrue(Gadgets.IsFellowshipGadget(GadgetKind.MedalOfIntellect));

        Assert.IsFalse(Gadgets.IsFellowshipGadget(GadgetKind.Lens));
        Assert.IsFalse(Gadgets.IsFellowshipGadget(GadgetKind.MaskOfGuile));
        Assert.IsFalse(Gadgets.IsFellowshipGadget(GadgetKind.None));
    }

    [TestMethod]
    public void GadgetManaCost_IsPropertyInt556()
    {
        Assert.AreEqual(556, (int)PropertyInt.GadgetManaCost);
    }

    [TestMethod]
    public void Mana_PaysForAUse_AndCountsDownToZero()
    {
        Assert.IsTrue(Gadgets.HasManaForUse(500, 50));
        Assert.IsTrue(Gadgets.HasManaForUse(50, 50));
        Assert.IsFalse(Gadgets.HasManaForUse(49, 50));
        Assert.IsFalse(Gadgets.HasManaForUse(null, 50));
        Assert.IsTrue(Gadgets.HasManaForUse(null, null)); // no cost set: always usable

        Assert.AreEqual(450, Gadgets.ManaAfterUse(500, 50));
        Assert.AreEqual(0, Gadgets.ManaAfterUse(50, 50));
        Assert.AreEqual(0, Gadgets.ManaAfterUse(30, 50));
    }

    [TestMethod]
    public void Grade_ComesFromTheGadgetsSpell()
    {
        Assert.AreEqual(1, Gadgets.GetGrade(GadgetKind.HornOfLeadership, 6895));
        Assert.AreEqual(7, Gadgets.GetGrade(GadgetKind.HornOfLeadership, 6901));
        Assert.AreEqual(1, Gadgets.GetGrade(GadgetKind.MedalOfVigor, 6902));
        Assert.AreEqual(7, Gadgets.GetGrade(GadgetKind.MedalOfIntellect, 6915));
        Assert.AreEqual(4, Gadgets.GetGrade(GadgetKind.MaskOfGuile, 6926));
        Assert.AreEqual(0, Gadgets.GetGrade(GadgetKind.HornOfLeadership, 6902)); // a Medal's spell
        Assert.AreEqual(0, Gadgets.GetGrade(GadgetKind.None, 6895));
    }

    [TestMethod]
    public void HornUsesLeadership_MedalsLoyalty_LensAndMaskNothing()
    {
        Assert.AreEqual(Skill.Leadership, Gadgets.BonusSkill(GadgetKind.HornOfLeadership));
        Assert.AreEqual(Skill.Loyalty, Gadgets.BonusSkill(GadgetKind.MedalOfVigor));
        Assert.AreEqual(Skill.Loyalty, Gadgets.BonusSkill(GadgetKind.MedalOfIntellect));
        Assert.IsNull(Gadgets.BonusSkill(GadgetKind.Lens));
        Assert.IsNull(Gadgets.BonusSkill(GadgetKind.MaskOfGuile));
    }

    [TestMethod]
    public void SkillBonus_IsUpToHalfTheBuff_CappedAt200()
    {
        Assert.AreEqual(2, Gadgets.SkillBonus(GadgetKind.HornOfLeadership, 1, 200)); // Lead Horn 4 + 2
        Assert.AreEqual(14, Gadgets.SkillBonus(GadgetKind.HornOfLeadership, 7, 200)); // Platinum Horn 28 + 14
        Assert.AreEqual(14, Gadgets.SkillBonus(GadgetKind.HornOfLeadership, 7, 350)); // past the cap
        Assert.AreEqual(7, Gadgets.SkillBonus(GadgetKind.HornOfLeadership, 7, 100));
        Assert.AreEqual(0, Gadgets.SkillBonus(GadgetKind.HornOfLeadership, 1, 99)); // rounds down
        Assert.AreEqual(0, Gadgets.SkillBonus(GadgetKind.HornOfLeadership, 5, 0)); // no allegiance
        Assert.AreEqual(0, Gadgets.SkillBonus(GadgetKind.HornOfLeadership, 0, 200));

        Assert.AreEqual(3, Gadgets.SkillBonus(GadgetKind.MedalOfVigor, 1, 200)); // Lead Medal 6 + 3
        Assert.AreEqual(21, Gadgets.SkillBonus(GadgetKind.MedalOfVigor, 7, 200)); // Platinum Medal 42 + 21
        Assert.AreEqual(21, Gadgets.SkillBonus(GadgetKind.MedalOfIntellect, 7, 500));
        Assert.AreEqual(10, Gadgets.SkillBonus(GadgetKind.MedalOfIntellect, 7, 100)); // rounds down
    }

    [TestMethod]
    public void HornAndMedalSpells_AreFellowshipBuffs()
    {
        Assert.IsFalse(Gadgets.IsFellowshipBuff(6894));
        Assert.IsTrue(Gadgets.IsFellowshipBuff(6895));
        Assert.IsTrue(Gadgets.IsFellowshipBuff(6915));
        Assert.IsFalse(Gadgets.IsFellowshipBuff(6916)); // Lens
        Assert.IsFalse(Gadgets.IsFellowshipBuff(6929)); // Mask
    }

    [TestMethod]
    public void JoiningAFellowship_SharesTheBestBuffOfEachKind()
    {
        static PropertiesEnchantmentRegistry Buff(int spellId, ushort category, uint power, double start) =>
            new()
            {
                SpellId = spellId,
                SpellCategory = (SpellCategory)category,
                PowerLevel = power,
                Duration = 1800,
                StartTime = start,
            };

        var lowHorn = Buff(6895, 609, 1, 0);
        var horn = Buff(6901, 609, 7, -600);
        var olderHorn = Buff(6901, 609, 7, -900);
        var medal = Buff(6902, 610, 1, -60);
        var expired = Buff(6909, 611, 1, -1800);
        var lens = Buff(6916, 612, 1, 0);
        var fellows = new[] { lowHorn, olderHorn, horn, medal, expired, lens };

        CollectionAssert.AreEquivalent(new[] { horn, medal }, Gadgets.GetBuffsToShare(fellows, []));

        // their own is as strong and lasts longer
        CollectionAssert.AreEquivalent(new[] { medal }, Gadgets.GetBuffsToShare(fellows, [Buff(6901, 609, 7, -10)]));

        // their own is weaker
        CollectionAssert.AreEquivalent(new[] { horn, medal }, Gadgets.GetBuffsToShare(fellows, [lowHorn]));
    }

    [TestMethod]
    public void Jewelers_SellTheMoldsAndFrames_SmithsSellTheSmeltingPot()
    {
        var wcids = VendorBaseItems.JewelerItems.Select(item => item.Item4).ToHashSet();

        foreach (var wcid in new uint[] { 1069001, 1069002, 1069003, 1069004, 1069005 })
        {
            Assert.IsTrue(wcids.Contains(wcid), $"{wcid} not sold by Jewelers");
        }

        Assert.IsFalse(wcids.Contains(1069006u), "the Smelting Pot moved to the smiths");

        foreach (var smith in new[] { VendorBaseItems.BlacksmithItems, VendorBaseItems.ArmorerItems, VendorBaseItems.WeaponsmithItems })
        {
            Assert.IsTrue(smith.Any(item => item.Item4 == 1069006), "a smith doesn't sell the Smelting Pot");
        }
    }

    [TestMethod]
    public void SmeltingPotAndLenseFrame_AreReagents()
    {
        Assert.IsTrue(CraftingReagents.IsReagent(1069006));
        Assert.IsTrue(CraftingReagents.IsReagent(1069005));
        Assert.IsFalse(CraftingReagents.IsReagent(1069001)); // the molds are tools
    }
}
