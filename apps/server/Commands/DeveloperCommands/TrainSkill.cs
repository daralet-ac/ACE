using System;
using System.Linq;
using ACE.Entity.Enum;
using ACE.Server.Commands.Handlers;
using ACE.Server.Network;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.WorldObjects;

namespace ACE.Server.Commands.DeveloperCommands;

/// <summary>
/// Sets one of your own skills to untrained, trained or specialized, for testing.
/// These are free: no skill credits are spent or refunded, and no skill xp is refunded.
/// </summary>
public class TrainSkill
{
    [CommandHandler(
        "trainskill",
        AccessLevel.Developer,
        CommandHandlerFlag.RequiresWorld,
        1,
        "Trains one of your skills, free of skill credits",
        "<skill name>, e.g. /trainskill Weaponsmithing or /trainskill melee defense"
    )]
    public static void HandleTrainSkill(Session session, params string[] parameters)
    {
        SetAdvancement(session, parameters, SkillAdvancementClass.Trained);
    }

    [CommandHandler(
        "specializeskill",
        AccessLevel.Developer,
        CommandHandlerFlag.RequiresWorld,
        1,
        "Specializes one of your skills, training it first if needed, free of skill credits",
        "<skill name>"
    )]
    public static void HandleSpecializeSkill(Session session, params string[] parameters)
    {
        SetAdvancement(session, parameters, SkillAdvancementClass.Specialized);
    }

    [CommandHandler(
        "untrainskill",
        AccessLevel.Developer,
        CommandHandlerFlag.RequiresWorld,
        1,
        "Untrains one of your skills. Its ranks and skill xp are dropped, not refunded",
        "<skill name>"
    )]
    public static void HandleUntrainSkill(Session session, params string[] parameters)
    {
        SetAdvancement(session, parameters, SkillAdvancementClass.Untrained);
    }

    /// <summary>
    /// Finds a skill by its enum name or its display name, ignoring case and spaces:
    /// "Weaponsmithing", "melee defense" and "PhysicalDefense" all work.
    /// </summary>
    public static bool TryParseSkill(string text, out Skill skill)
    {
        skill = Skill.None;

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var wanted = Normalize(text);

        foreach (var candidate in Enum.GetValues<Skill>())
        {
            if (candidate == Skill.None)
            {
                continue;
            }

            if (Normalize(candidate.ToString()) == wanted || Normalize(candidate.ToSentence()) == wanted)
            {
                skill = candidate;
                return true;
            }
        }

        return false;
    }

    private static string Normalize(string text)
    {
        return new string(text.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
    }

    private static void SetAdvancement(Session session, string[] parameters, SkillAdvancementClass wanted)
    {
        var text = string.Join(" ", parameters);

        if (!TryParseSkill(text, out var skill))
        {
            CommandHandlerHelper.WriteOutputInfo(
                session,
                $"\"{text}\" isn't a skill. Use its name, e.g. Weaponsmithing, Weaving or Melee Defense."
            );
            return;
        }

        var player = session.Player;
        var creatureSkill = player.GetCreatureSkill(skill);
        var name = skill.ToSentence();

        if (creatureSkill.AdvancementClass == wanted)
        {
            CommandHandlerHelper.WriteOutputInfo(session, $"Your {name} is already {Describe(wanted)}.");
            return;
        }

        var before = creatureSkill.AdvancementClass;

        switch (wanted)
        {
            case SkillAdvancementClass.Trained:
                // from specialized this keeps the skill xp, as the temple does
                creatureSkill.AdvancementClass = SkillAdvancementClass.Trained;
                creatureSkill.InitLevel = 0;
                creatureSkill.Ranks = (ushort)
                    Player.CalcSkillRank(SkillAdvancementClass.Trained, creatureSkill.ExperienceSpent);
                break;

            case SkillAdvancementClass.Specialized:
                creatureSkill.AdvancementClass = SkillAdvancementClass.Specialized;
                creatureSkill.InitLevel = 10;
                creatureSkill.Ranks = (ushort)
                    Player.CalcSkillRank(SkillAdvancementClass.Specialized, creatureSkill.ExperienceSpent);
                break;

            default:
                creatureSkill.AdvancementClass = SkillAdvancementClass.Untrained;
                creatureSkill.InitLevel = 0;
                creatureSkill.Ranks = 0;
                creatureSkill.ExperienceSpent = 0;
                break;
        }

        player.SaveBiotaToDatabase();
        session.Network.EnqueueSend(new GameMessagePrivateUpdateSkill(player, creatureSkill));

        CommandHandlerHelper.WriteOutputInfo(
            session,
            $"Your {name} is now {Describe(wanted)} (was {Describe(before)}), at {creatureSkill.Current}."
        );
    }

    private static string Describe(SkillAdvancementClass advancement)
    {
        return advancement switch
        {
            SkillAdvancementClass.Specialized => "specialized",
            SkillAdvancementClass.Trained => "trained",
            _ => "untrained",
        };
    }
}
