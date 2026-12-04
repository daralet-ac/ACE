using System.Collections.Generic;
using System.Linq;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Server.Entity.Actions;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.WorldObjects;

partial class Player
{
    /// <summary>
    /// The skill rework (Thievery became Lockpick, stealth moved to Deception, and Lockpick, Perception and Deception
    /// changed credit costs) resets those three skills once per character, on the first login after it: their skill
    /// credits are refunded at the costs the character paid, along with all the experience spent on them, so the
    /// player can buy them again at the new costs. Runs before the client is sent the skill list.
    /// </summary>
    public void MigrateSkillRework()
    {
        if (GetProperty(PropertyBool.SkillReworkMigrated) == true)
        {
            return;
        }

        SetProperty(PropertyBool.SkillReworkMigrated, true);

        var resetSkills = new List<Skill>();
        var creditsRefunded = 0;
        long experienceRefunded = 0;

        foreach (var skill in SkillRework.ResetSkills)
        {
            var creatureSkill = GetCreatureSkill(skill, false);

            if (creatureSkill == null || creatureSkill.AdvancementClass < SkillAdvancementClass.Trained)
            {
                continue;
            }

            creditsRefunded += SkillRework.GetOldCreditsSpent(skill, creatureSkill.AdvancementClass);
            experienceRefunded += creatureSkill.ExperienceSpent;

            creatureSkill.AdvancementClass = SkillAdvancementClass.Untrained;
            creatureSkill.InitLevel = 0;
            creatureSkill.ExperienceSpent = 0;
            creatureSkill.Ranks = 0;

            resetSkills.Add(skill);
        }

        if (resetSkills.Count == 0)
        {
            return;
        }

        AvailableSkillCredits = (AvailableSkillCredits ?? 0) + creditsRefunded;
        AvailableExperience = (AvailableExperience ?? 0) + experienceRefunded;

        ChangesDetected = true;

        _log.Information(
            "[SKILL REWORK] {Player} (0x{Guid}) reset {Skills}, refunded {Credits} skill credits and {Experience} experience",
            Name,
            Guid,
            string.Join(", ", resetSkills),
            creditsRefunded,
            experienceRefunded
        );

        var message =
            $"The {string.Join(", ", resetSkills.Select(s => s.ToSentence()))} skill{(resetSkills.Count > 1 ? "s have" : " has")} changed, "
            + $"so {(resetSkills.Count > 1 ? "they have" : "it has")} been reset. {creditsRefunded} skill credits and all the experience you spent "
            + $"on {(resetSkills.Count > 1 ? "them" : "it")} have been refunded to you. Thievery is now Lockpick, Stealth now uses Deception, "
            + "and Lockpick, Perception and Deception have new costs.";

        var actionChain = new ActionChain();
        actionChain.AddDelaySeconds(10.0f);
        actionChain.AddAction(
            this,
            () => Session.Network.EnqueueSend(new GameMessageSystemChat(message, ChatMessageType.Broadcast))
        );
        actionChain.EnqueueChain();
    }
}

/// <summary>
/// The rules of the skill rework migration, kept apart from Player so they can be tested without a database.
/// </summary>
public static class SkillRework
{
    /// <summary>
    /// The skills reset by the migration: their costs changed, and Lockpick lost stealth to Deception
    /// </summary>
    public static readonly IReadOnlyList<Skill> ResetSkills = [Skill.Lockpick, Skill.Perception, Skill.Deception];

    /// <summary>
    /// The credits a character paid for these skills before the rework (trained cost, then the extra to specialize):
    /// Thievery 8 + 8, Perception 6 + 6, Deception 6 + 6.
    /// </summary>
    private static readonly IReadOnlyDictionary<Skill, (int Trained, int Specialize)> OldCreditCosts =
        new Dictionary<Skill, (int, int)>
        {
            { Skill.Lockpick, (8, 8) },
            { Skill.Perception, (6, 6) },
            { Skill.Deception, (6, 6) },
        };

    /// <summary>
    /// The credits a character spent on skill before the rework, at advancementClass
    /// </summary>
    public static int GetOldCreditsSpent(Skill skill, SkillAdvancementClass advancementClass)
    {
        if (!OldCreditCosts.TryGetValue(skill, out var cost))
        {
            return 0;
        }

        return advancementClass switch
        {
            SkillAdvancementClass.Trained => cost.Trained,
            SkillAdvancementClass.Specialized => cost.Trained + cost.Specialize,
            _ => 0,
        };
    }

    /// <summary>
    /// The Deception mod an item ends up with once its removed Thievery mod is added to it
    /// </summary>
    public static double? MergeThieveryIntoDeception(double? deception, double? thievery)
    {
        if (thievery is not { } thieveryMod || thieveryMod == 0)
        {
            return deception;
        }

        return (deception ?? 0) + thieveryMod;
    }

    /// <summary>
    /// The skill id a Sigil Puzzle Box of Treachery stored before the rework (Thievery, now Lockpick), and its effect id
    /// </summary>
    public const string OldTreacheryAllowedSkills = "23";

    public const int OldTreacheryEffectId = 0;
}
