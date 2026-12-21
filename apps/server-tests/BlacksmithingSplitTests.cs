using System.Linq;
using ACE.Entity.Enum;
using ACE.Server.Entity;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class BlacksmithingSplitTests
{
    [TestMethod]
    public void SkillIds_MatchTheSkillTable()
    {
        // the dat SkillTable entries (portal iteration 30114) are keyed by these ids, and characters store skills by id
        Assert.AreEqual(28, (int)Skill.Weaponsmithing);
        Assert.AreEqual(17, (int)Skill.Armorsmithing);
        Assert.AreEqual("Weaponsmithing", Skill.Weaponsmithing.ToSentence());
        Assert.AreEqual("Armorsmithing", Skill.Armorsmithing.ToSentence());
    }

    [TestMethod]
    public void BothSkills_AreValidSkills()
    {
        Assert.IsTrue(SkillHelper.ValidSkills.Contains(Skill.Weaponsmithing));
        Assert.IsTrue(SkillHelper.ValidSkills.Contains(Skill.Armorsmithing));
    }

    [TestMethod]
    public void Metals_AreWeaponsmithingOnWeapons_ArmorsmithingOnHeavyArmor()
    {
        // five each; Brass and Silver are listed under Weaponsmithing and use Armorsmithing on Heavy armor
        foreach (var metal in new[] { MaterialType.Iron, MaterialType.Copper, MaterialType.Brass, MaterialType.Silver, MaterialType.Pyreal })
        {
            Assert.AreEqual(Skill.Weaponsmithing, Salvage.TinkeringTarget[metal], metal.ToString());
        }

        foreach (var metal in new[] { MaterialType.Steel, MaterialType.Bronze, MaterialType.Gold })
        {
            Assert.AreEqual(Skill.Armorsmithing, Salvage.TinkeringTarget[metal], metal.ToString());
        }
    }

    [TestMethod]
    public void Metals_StillBankAsBlacksmithing()
    {
        Assert.AreEqual(BankCategory.Blacksmithing, BankCategories.SalvageKindOf(MaterialType.Steel));
    }

    [TestMethod]
    public void CraftContracts_MatchTheContractTable()
    {
        // contract ids are keys in the portal.dat ContractTable (iteration 30115); the implicit enum values must not shift
        Assert.AreEqual(344u, (uint)ContractId.Contract_344_Crafting_Skill__Weaponsmithing);
        Assert.AreEqual(348u, (uint)ContractId.Contract_348_Crafting_Skill__Leatherworking);
        Assert.AreEqual(362u, (uint)ContractId.Contract_362_Sigil_Slot__Blue);
        CollectionAssert.AreEqual(new uint[] { 376, 377 }, SplitCraftContracts.Ids.ToArray());
    }

    [TestMethod]
    public void SplitCraftContracts_GoOnlyToCharactersPastTheHornWithoutThem()
    {
        Assert.IsTrue(SplitCraftContracts.ShouldGive(hasStartFlag: true, hasContract: false));
        Assert.IsFalse(SplitCraftContracts.ShouldGive(hasStartFlag: true, hasContract: true));
        Assert.IsFalse(SplitCraftContracts.ShouldGive(hasStartFlag: false, hasContract: false));
    }

    [TestMethod]
    public void FormerBlacksmiths_GetArmorsmithing_OthersDoNot()
    {
        Assert.IsTrue(
            BlacksmithingSplit.ShouldGrantArmorsmithing(SkillAdvancementClass.Trained, SkillAdvancementClass.Untrained)
        );
        Assert.IsTrue(
            BlacksmithingSplit.ShouldGrantArmorsmithing(SkillAdvancementClass.Specialized, SkillAdvancementClass.Untrained)
        );
        Assert.IsFalse(
            BlacksmithingSplit.ShouldGrantArmorsmithing(SkillAdvancementClass.Untrained, SkillAdvancementClass.Untrained)
        );
        Assert.IsFalse(
            BlacksmithingSplit.ShouldGrantArmorsmithing(SkillAdvancementClass.Trained, SkillAdvancementClass.Trained)
        );
    }
}
