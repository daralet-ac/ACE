using ACE.Common;
using ACE.Entity.Enum;

namespace ACE.Server.WorldObjects;

/// <summary>
/// SKILL BONUS - Perception: once per hit, a player with Perception trained rolls it against the target's Deception.
/// On a success the hit gets all of these, doubled with Perception specialized, each added on top of every other bonus:
/// armor and ward penetration, critical chance, and critical damage.
/// </summary>
public readonly record struct PerceptionHitBonus(float Penetration, float CritChance, float CritDamage)
{
    public const float TrainedPenetration = 0.025f;
    public const float TrainedCritChance = 0.01f;
    public const float TrainedCritDamage = 0.10f;

    public const float SpecializedMultiplier = 2.0f;

    /// <summary>
    /// SPEC BONUS - Perception: the most a specialized player's chance to prevent an incoming critical hit (melee, missile
    /// or spell) can be, reached once their Perception matches the attacker's Deception
    /// </summary>
    public const float SpecializedCriticalDefenseMaxChance = 0.10f;

    public static readonly PerceptionHitBonus None = new(0.0f, 0.0f, 0.0f);

    public bool IsActive => Penetration > 0 || CritChance > 0 || CritDamage > 0;

    /// <summary>
    /// The bonus for a successful roll at advancementClass
    /// </summary>
    public static PerceptionHitBonus ForAdvancementClass(SkillAdvancementClass advancementClass)
    {
        var multiplier = advancementClass switch
        {
            SkillAdvancementClass.Trained => 1.0f,
            SkillAdvancementClass.Specialized => SpecializedMultiplier,
            _ => 0.0f,
        };

        return new PerceptionHitBonus(
            TrainedPenetration * multiplier,
            TrainedCritChance * multiplier,
            TrainedCritDamage * multiplier
        );
    }
}

partial class Player
{
    /// <summary>
    /// Rolls this player's Perception against target's Deception for one hit (see PerceptionHitBonus)
    /// </summary>
    public PerceptionHitBonus RollPerceptionHitBonus(WorldObject target)
    {
        if (target is not Creature creatureTarget || creatureTarget == this)
        {
            return PerceptionHitBonus.None;
        }

        var perception = GetCreatureSkill(Skill.Perception);
        if (perception.AdvancementClass < SkillAdvancementClass.Trained)
        {
            return PerceptionHitBonus.None;
        }

        var chance = SkillCheck.GetSkillChance(GetModdedPerceptionSkill(), creatureTarget.GetModdedDeceptionSkill());
        if (chance <= ThreadSafeRandom.Next(0.0f, 1.0f))
        {
            return PerceptionHitBonus.None;
        }

        return PerceptionHitBonus.ForAdvancementClass(perception.AdvancementClass);
    }
}
