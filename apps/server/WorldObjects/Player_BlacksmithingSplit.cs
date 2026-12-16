using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;

namespace ACE.Server.WorldObjects;

partial class Player
{
    /// <summary>
    /// Blacksmithing (skill 28) was split into Weaponsmithing (still 28) and Armorsmithing (17). A character that had
    /// Blacksmithing keeps it as Weaponsmithing, and on their first login after the split is also given Armorsmithing at
    /// the same advancement class and experience. Runs once per character (BlacksmithingSplitMigrated).
    /// </summary>
    public void MigrateBlacksmithingSplit()
    {
        if (GetProperty(PropertyBool.BlacksmithingSplitMigrated) == true)
        {
            return;
        }

        SetProperty(PropertyBool.BlacksmithingSplitMigrated, true);

        var weaponsmithing = GetCreatureSkill(Skill.Weaponsmithing);
        var armorsmithing = GetCreatureSkill(Skill.Armorsmithing);

        if (!BlacksmithingSplit.ShouldGrantArmorsmithing(weaponsmithing.AdvancementClass, armorsmithing.AdvancementClass))
        {
            return;
        }

        armorsmithing.AdvancementClass = weaponsmithing.AdvancementClass;
        armorsmithing.InitLevel = weaponsmithing.InitLevel;
        armorsmithing.ExperienceSpent = weaponsmithing.ExperienceSpent;
        armorsmithing.Ranks = weaponsmithing.Ranks;

        // Armorsmithing is free for a former Blacksmith, but it still counts toward the trade skill limit, capped
        var tradeSkills = QuestManager.GetCurrentSolves(TailoringSplit.TradeSkillQuest);
        var newTradeSkills = TailoringSplit.TradeSkillsAfterGrant(tradeSkills);
        if (newTradeSkills > tradeSkills)
        {
            QuestManager.SetQuestCompletions(TailoringSplit.TradeSkillQuest, newTradeSkills);
        }

        ChangesDetected = true;

        _log.Information(
            "[BLACKSMITHING SPLIT] {Player} (0x{Guid:X8}) had Blacksmithing ({Class}), given Armorsmithing at the same level",
            Name,
            Guid.Full,
            weaponsmithing.AdvancementClass
        );
    }
}

/// <summary>
/// The rules of the Blacksmithing split migration, kept apart from Player so they can be tested without a database.
/// The trade skill count and cap are the Tailoring split's (TailoringSplit.TradeSkillsAfterGrant).
/// </summary>
public static class BlacksmithingSplit
{
    public static bool ShouldGrantArmorsmithing(SkillAdvancementClass blacksmithing, SkillAdvancementClass armorsmithing)
    {
        return blacksmithing >= SkillAdvancementClass.Trained && armorsmithing < SkillAdvancementClass.Trained;
    }
}
