using System;
using System.Linq;
using ACE.Entity.Enum;
using ACE.Server.Managers;

namespace ACE.Server.WorldObjects;

partial class Player
{
    /// <summary>
    /// How many trade skills this character has trained
    /// </summary>
    public int GetTrainedTradeSkillCount()
    {
        return Skills.Values.Count(s =>
            s.AdvancementClass >= SkillAdvancementClass.Trained && IsTradeSkill(s.Skill)
        );
    }

    /// <summary>
    /// The trainers go by the TradeSkill quest's completions. Sets them to the trade skills the character really has, so
    /// one trained or untrained some other way (admin commands, a gem, enlightenment) can't leave room for more.
    /// </summary>
    public void SyncTradeSkillQuest()
    {
        var current = QuestManager.GetCurrentSolves(TailoringSplit.TradeSkillQuest);
        var expected = TradeSkillLimit.QuestCompletions(GetTrainedTradeSkillCount());

        if (expected == 0)
        {
            if (QuestManager.HasQuest(TailoringSplit.TradeSkillQuest))
            {
                QuestManager.Erase(TailoringSplit.TradeSkillQuest);
            }
        }
        else if (current != expected)
        {
            QuestManager.SetQuestCompletions(TailoringSplit.TradeSkillQuest, expected);
        }
    }
}

/// <summary>
/// The rules of the trade skill limit, kept apart from Player so they can be tested without a database.
/// </summary>
public static class TradeSkillLimit
{
    /// <summary>
    /// What the TradeSkill quest should say for this many trained trade skills. Capped: the trainers only turn away a
    /// character at exactly the limit, and the Tailoring and Blacksmithing splits left some with more.
    /// </summary>
    public static int QuestCompletions(int trainedTradeSkills)
    {
        return Math.Clamp(trainedTradeSkills, 0, TailoringSplit.MaxTradeSkills);
    }

    public static bool CanTrainAnother(int trainedTradeSkills)
    {
        return trainedTradeSkills < TailoringSplit.MaxTradeSkills;
    }

    public static bool IsTradeSkillQuest(string questFormat)
    {
        return questFormat != null
            && QuestManager
                .GetQuestName(questFormat)
                .Equals(TailoringSplit.TradeSkillQuest, StringComparison.OrdinalIgnoreCase);
    }
}
