using System;
using ACE.Entity.Enum;
using ACE.Server.Arena;
using ACE.Server.Managers;
using ACE.Server.WorldObjects;
using System.Collections.Concurrent;
using Serilog;

namespace ACE.Server.Entity;

public static class LevelScaling
{
    /* Level scaling is active when two main conditions are met:
     *  -A player has Shrouded active from using a Stone of Shrouding.
     *  -The player is in combat with an enemy that is lower level than them.
     *
     * When level scaling is active, the following adjustments are made to the player and enemy:
     *  -During player attacks on the enemy:
     *   -Player attack skill is scaled down.
     *   -Player damage is scaled down based on monster average max health, then by the ratio of the kill-time
     *    targets at the two levels, so a Shrouded player kills a monster in the time a native at its level does.
     *   -Monster armor/ward is scaled up.
     *  -During enemy attacks on the player
     *   -Player defense skill is reduced by the difference in average defense skill between the two levels.
     *   -Monster damage is scaled up based on player average max health.
     *   -Player armor/ward mitigation is scaled down.
     *   -Player resistance is scaled down.
     *  -During player heals on other players:
     *   -Player heal amount is scaled down based on the target's level.
     *
     * Player defense, armor/ward, and resistance are scaled so that however far above or below the average a
     * player's gear is at their own level, it's worth the same at every lower level too. See
     * GetPlayerArmorWardModScalar() and GetScaledPlayerDefenseSkill().
     *
     * Gear only steps up at the start of a tier, but the targets climb through it, so the player's side of the
     * gear-based ratios is read at a gear level, never below the monster's level (GetGearLevel):
     *  -Armor/ward at their tier's first level (GetArmorWardGearLevel): armor and ward only change with the next
     *   tier's set, which has a level requirement.
     *  -The monster health, armor and kill time their damage is measured against halfway from their tier's first
     *   level to their own (GetDamageGearLevel), for the attributes and skills that do grow within a tier, as player
     *   health and skills already climb at half weight (GetRangeAndStatWeight).
     * The same gear in every tier then grows about 1.4x as hard from the tier's first level to its last.
     *
     * Monster stats and the reference player they're authored against come from TierPower, the same tables
     * Creature_ArchetypeSystem builds monsters from, so the two always agree.
     *
     * Fellowship-required dungeons require everyone to be Shrouded, and their monsters are all the dungeon's level.
     * Everyone there is scaled to the monster's level whichever is higher, and kills at the fellowship kill-time
     * target (TierPower.FellowshipKillTime) instead of the monster level's.
     *
     * An arena duel scales the higher-level fighter down to their opponent's level the same way, with the opponent
     * in the monster's place (ArenaManager.IsDuel), whether or not anyone is Shrouded. A player is not a monster,
     * so in a duel the monster tables are left out: damage both ways follows the fighters' average health at their
     * levels, and the higher fighter's also the weapon power of the two tiers (GetDuelDamageScalar), instead of the
     * monster's health and armor. Everyone in a duel wears the bottom roll of their tier's armor and ward
     * (LootGenerationFactory.GetArenaStats), so that is what the scaling is measured against (GetDuelArmorWardModRatio),
     * not the better rolls a player is expected to have against monsters.
     */

    /// <summary>
    /// Scaling never goes below this level: the tables don't go lower. Nobody is scaled against a monster, or an opponent, below it.
    /// </summary>
    public const int MinimumScaledLevel = 10;

    private static readonly ILogger _log = Log.ForContext(typeof(LevelScaling));

    private static readonly int[] AvgPlayerHealthPerTier = [75, 110, 170, 200, 230, 260, 300, 350, 400];
    // a shield's armor level only feeds the block check, and shields kept their old tier ranges (TierPower), so
    // they're scaled by these. Body armor and ward use TierPower's reference player (GetArmorWardModRatio).
    private static readonly int[] AvgPlayerArmorWardPerTier = [50, 100, 200, 300, 400, 500, 600, 700, 800];
    private static readonly int[] AvgPlayerAttributePerTier = [100, 125, 175, 200, 215, 230, 250, 270, 290];
    // Monster attack/defense are set a flat amount above these (Creature_ArchetypeSystem's EnemySkillGap, built from its
    // avgPlayerPhysicalMagicDefense), so a Shrouded player scaled to a monster's level gets the same evade odds a native
    // does. Keep these matching avgPlayerPhysicalMagicDefense.
    internal static readonly int[] AvgPlayerAttackSkillPerTier = [10, 60, 90, 120, 150, 180, 225, 300, 500];
    internal static readonly int[] AvgPlayerDefenseSkillPerTier = [10, 60, 90, 120, 150, 180, 225, 300, 500];
    private static readonly float[] AvgPlayerResistancePerTier = [1.0f, 1.0f, 0.9f, 0.9f, 0.85f, 0.8f, 0.8f, 0.75f, 0.75f];
    private static readonly float[] AvgPlayerBoostPerTier = [5.0f, 7.5f, 12.5f, 17.5f, 22.5f, 27.5f, 32.5f, 37.5f, 42.5f];

    // fellowship-required landblocks and the first monster level seen in each, for the dungeon-level warning
    private static readonly ConcurrentDictionary<uint, int> FellowshipDungeonLevels = new();

    /// <summary>
    /// Damage multiplier from monster health scaling, for an attack on a player (damage dealt by the monster)
    /// or on a monster (damage taken by the monster)
    /// </summary>
    public static float GetMonsterHealthDamageScalar(Creature attacker, Creature defender)
    {
        return defender is Player playerDefender
            ? GetMonsterDamageDealtHealthScalar(playerDefender, attacker)
            : GetMonsterDamageTakenHealthScalar(attacker, defender);
    }

    public static float GetMonsterDamageDealtHealthScalar(Creature player, Creature monster)
    {
        if (IsArenaDuel(player, monster))
        {
            return GetDuelDamageScalar(monster, player);
        }

        if (!CanScalePlayer(player, monster))
        {
            return 1.0f;
        }

        if (player.Level == null)
        {
            _log.Error("LevelScaling.GetMonsterDamageDealtHealthScalar() - Player ({Player}) level is null. Scaling set to x1.0.", player.Name);
            return 1.0f;
        }

        if (monster.Level == null)
        {
            _log.Error("LevelScaling.GetMonsterDamageDealtHealthScalar() - Monster ({Monster}) level is null. Scaling set to x1.0.", monster.Name);
            return 1.0f;
        }


        var statAtPlayerLevel = GetPlayerHealthAtLevel(player.Level.Value);
        var statAtMonsterLevel = GetPlayerHealthAtLevel(monster.Level.Value);

        if (PropertyManager.GetBool("debug_level_scaling_system").Item)
        {
            Console.WriteLine(
                $"\nGetMonsterDamageDealtHealthScalar(Player {player.Name}, Monster {monster.Name})"
                + $"\n  statAtPlayerLevel ({player.Level}): {statAtPlayerLevel}, statAtMonsterLevel ({monster.Level}): {statAtMonsterLevel}, scalarMod: {(float)statAtPlayerLevel / statAtMonsterLevel}"
            );
        }

        return (float)statAtPlayerLevel / statAtMonsterLevel;
    }

    public static float GetMonsterDamageTakenHealthScalar(Creature player, Creature monster)
    {
        if (IsArenaDuel(player, monster))
        {
            return GetDuelDamageScalar(player, monster);
        }

        if (!CanScalePlayer(player, monster))
        {
            return 1.0f;
        }

        if (player.Level == null)
        {
            _log.Error("LevelScaling.GetMonsterDamageTakenHealthScalar() - Player ({Player}) level is null. Scaling set to x1.0.", player.Name);
            return 1.0f;
        }

        if (monster.Level == null)
        {
            _log.Error("LevelScaling.GetMonsterDamageTakenHealthScalar() - Monster ({Monster}) level is null. Scaling set to x1.0.", monster.Name);
            return 1.0f;
        }


        var statAtPlayerLevel = GetMonsterHealthAtLevel(GetDamageGearLevel(player.Level.Value, monster.Level.Value));
        var statAtMonsterLevel = GetMonsterHealthAtLevel(monster.Level.Value);

        var fellowship = monster.CurrentLandblock?.IsFellowshipRequired() == true;

        if (fellowship)
        {
            CheckFellowshipDungeonLevel(monster);
        }

        var scalarMod = GetDamageTakenRatio(player.Level.Value, monster.Level.Value, fellowship);

        if (PropertyManager.GetBool("debug_level_scaling_system").Item)
        {
            Console.WriteLine(
                $"\nGetMonsterDamageTakenHealthScalar(Player {player.Name}, Monster {monster.Name})"
                + $"\n  statAtPlayerLevel: {statAtPlayerLevel}, statAtMonsterLevel: {statAtMonsterLevel}, scalarMod: {scalarMod}"
            );
        }

        return scalarMod;
    }

    /// <summary>
    /// The scalar on a Shrouded player's damage to a monster. The health ratio (and the monster's armor/ward, scaled
    /// separately) leaves the player killing it in the kill-time target of their gear level (GetDamageGearLevel); the
    /// kill-time ratio moves that to the target of the monster's level, or the fellowship target in a
    /// fellowship-required dungeon.
    /// </summary>
    internal static float GetDamageTakenRatio(int playerLevel, int monsterLevel, bool fellowship)
    {
        var gearLevel = GetDamageGearLevel(playerLevel, monsterLevel);

        var healthRatio = GetMonsterHealthAtLevel(monsterLevel) / GetMonsterHealthAtLevel(gearLevel);
        var killTimeTarget = fellowship ? TierPower.FellowshipKillTime : TierPower.GetKillTime(monsterLevel);

        return healthRatio * TierPower.GetKillTime(gearLevel) / killTimeTarget;
    }

    /// <summary>
    /// How far from their tier's first level to their own a scaled player's armor and ward are judged
    /// (GetArmorWardGearLevel): 0 judges the whole tier at its first level, 1 at the player's own level. Armor and ward
    /// only change with the next tier's set, which has a level requirement.
    /// </summary>
    public const float ArmorWardGearLevelWeight = 0.0f;

    /// <summary>
    /// How far from their tier's first level to their own a scaled player's damage is judged (GetDamageGearLevel), for
    /// the attributes and skills that grow within a tier while their weapon doesn't
    /// </summary>
    public const float DamageGearLevelWeight = 0.5f;

    /// <summary>
    /// The level a scaled player's armor and ward are judged at (ArmorWardGearLevelWeight, GetGearLevel)
    /// </summary>
    internal static float GetArmorWardGearLevel(int playerLevel, int monsterLevel) =>
        GetGearLevel(playerLevel, monsterLevel, ArmorWardGearLevelWeight);

    /// <summary>
    /// The level a scaled player's damage is judged at: the monster health, armor and kill time it's measured against
    /// (DamageGearLevelWeight, GetGearLevel)
    /// </summary>
    internal static float GetDamageGearLevel(int playerLevel, int monsterLevel) =>
        GetGearLevel(playerLevel, monsterLevel, DamageGearLevelWeight);

    /// <summary>
    /// The level a scaled player's gear is judged at, the given weight of the way from their tier's first level to
    /// their own. Gear only steps up at a tier's first level (armor's wield level, weapons' attribute requirement),
    /// while the targets climb all through the tier, so judged at their own level a level 19 in the best T1 gear was
    /// held to targets near T2's.
    ///
    /// Never below the monster's level, so scaling never leaves a player stronger than meeting it unscaled, and a
    /// player scaled up to a higher monster (in a fellowship dungeon) keeps their own level.
    /// </summary>
    internal static float GetGearLevel(int playerLevel, int monsterLevel, float weight)
    {
        if (playerLevel <= monsterLevel)
        {
            return playerLevel;
        }

        var tierStart = TierPower.GetTierStartLevel(playerLevel);
        var gearLevel = tierStart + (playerLevel - tierStart) * weight;

        return Math.Max(gearLevel, monsterLevel);
    }

    /// <summary>
    /// Every monster in a fellowship-required dungeon should be the dungeon's level, since everyone there is scaled
    /// to it. Warns once per landblock when a monster's level differs from the first one seen there.
    /// </summary>
    private static void CheckFellowshipDungeonLevel(Creature monster)
    {
        var landblock = monster.CurrentLandblock.Id.Landblock;
        var dungeonLevel = FellowshipDungeonLevels.GetOrAdd(landblock, monster.Level.Value);

        if (dungeonLevel != monster.Level.Value && dungeonLevel > 0)
        {
            FellowshipDungeonLevels[landblock] = -1;

            _log.Warning(
                "LevelScaling - fellowship landblock {Landblock:X4}: {Monster} ({Wcid}) is level {Level}, but the dungeon's monsters are level {DungeonLevel}. Everyone is scaled to each monster's own level.",
                landblock,
                monster.Name,
                monster.WeenieClassId,
                monster.Level.Value,
                dungeonLevel
            );
        }
    }

    public static float GetMonsterArmorWardScalar(Creature player, Creature monster)
    {
        if (!CanScalePlayer(player, monster))
        {
            return 1.0f;
        }

        // an opponent in a duel is a player, whose armor is a player's: the higher fighter's damage is scaled instead (GetDuelDamageScalar)
        if (IsArenaDuel(player, monster))
        {
            return 1.0f;
        }

        if (player.Level == null)
        {
            _log.Error("LevelScaling.GetMonsterArmorWardScalar() - Player ({Player}) level is null. Scaling set to x1.0.", player.Name);
            return 1.0f;
        }

        if (monster.Level == null)
        {
            _log.Error("LevelScaling.GetMonsterArmorWardScalar() - Monster ({Monster}) level is null. Scaling set to x1.0.", monster.Name);
            return 1.0f;
        }


        var statAtPlayerLevel = GetMonsterArmorWardAtLevel(GetDamageGearLevel(player.Level.Value, monster.Level.Value));
        var statAtMonsterLevel = GetMonsterArmorWardAtLevel(monster.Level.Value);

        if (PropertyManager.GetBool("debug_level_scaling_system").Item)
        {
            Console.WriteLine(
                $"\nGetMonsterArmorWardScalar(Player {player.Name}, Monster {monster.Name})"
                + $"\n  statAtPlayerLevel: {statAtPlayerLevel}, statAtMonsterLevel: {statAtMonsterLevel}, scalarMod: {(float)statAtPlayerLevel / statAtMonsterLevel}"
            );
        }

        return (float)statAtPlayerLevel / statAtMonsterLevel;
    }

    /// <summary>
    /// Scales a player's armor/ward LEVEL. Still used for shields (Creature.GetShieldMod) -- body armor and
    /// ward use GetPlayerArmorWardModScalar(), which scales the mitigation instead.
    /// </summary>
    public static float GetPlayerArmorWardScalar(Creature player, Creature monster)
    {
        if (!CanScalePlayer(player, monster))
        {
            return 1.0f;
        }

        if (player.Level == null)
        {
            _log.Error("LevelScaling.GetPlayerArmorWardScalar() - Player ({Player}) level is null. Scaling set to x1.0.", player.Name);
            return 1.0f;
        }

        if (monster.Level == null)
        {
            _log.Error("LevelScaling.GetPlayerArmorWardScalar() - Monster ({Monster}) level is null. Scaling set to x1.0.", monster.Name);
            return 1.0f;
        }

        var statAtPlayerLevel = GetPlayerArmorWardAtLevel(player.Level.Value);
        var statAtMonsterLevel = GetPlayerArmorWardAtLevel(monster.Level.Value);

        if (PropertyManager.GetBool("debug_level_scaling_system").Item)
        {
            Console.WriteLine(
                $"\nGetPlayerArmorWardScalar(Player {player.Name}, Monster {monster.Name})"
                + $"\n  statAtPlayerLevel: {statAtPlayerLevel}, statAtMonsterLevel: {statAtMonsterLevel}, scalarMod: {(float)statAtMonsterLevel / statAtPlayerLevel}"
            );
        }

        return (float)statAtMonsterLevel / statAtPlayerLevel;
    }

    /// <summary>
    /// Scales a player's armor/ward mitigation: multiply this into the armor/ward mod AFTER
    /// SkillFormula.CalcArmorMod()/CalcWardMod(), not into the armor/ward level before it.
    ///
    /// Multiplying the level instead (GetPlayerArmorWardScalar) flattens the 100 / (100 + AL) curve for a
    /// scaled-down player, which strips most of the value of above-average armor in much lower-level content
    /// (a well-geared level 50 took up to 1.7x more damage in a level-10 capstone than in a level-50 one).
    /// Scaling the mitigation keeps a player's armor exactly as valuable, relative to the average at their own
    /// level, at every lower level: monster damage is authored against CalcArmorMod(average AL at the monster's
    /// level), so the monster's level cancels out. A player with exactly average armor gets the same result
    /// either way. Works for ward too, since SkillFormula.ArmorMod and WardMod are both 100.
    /// </summary>
    public static float GetPlayerArmorWardModScalar(Creature player, Creature monster, bool ward = false)
    {
        if (!CanScalePlayer(player, monster))
        {
            return 1.0f;
        }

        if (player.Level == null)
        {
            _log.Error("LevelScaling.GetPlayerArmorWardModScalar() - Player ({Player}) level is null. Scaling set to x1.0.", player.Name);
            return 1.0f;
        }

        if (monster.Level == null)
        {
            _log.Error("LevelScaling.GetPlayerArmorWardModScalar() - Monster ({Monster}) level is null. Scaling set to x1.0.", monster.Name);
            return 1.0f;
        }

        var scalarMod = IsArenaDuel(player, monster)
            ? GetDuelArmorWardModRatio(player.Level.Value, monster.Level.Value, ward)
            : GetArmorWardModRatio(player.Level.Value, monster.Level.Value, ward);

        if (PropertyManager.GetBool("debug_level_scaling_system").Item)
        {
            Console.WriteLine(
                $"\nGetPlayerArmorWardModScalar(Player {player.Name}, Monster {monster.Name}, ward {ward})"
                + $"\n  scalarMod: {scalarMod}"
            );
        }

        return scalarMod;
    }

    public static float GetPlayerAttributeScalar(Creature player, Creature monster)
    {
        return 1.0f; // TODO: determine if this is needed

        if (!CanScalePlayer(player, monster))
        {
            return 1.0f;
        }

        if (player.Level == null)
        {
            _log.Error("LevelScaling.GetPlayerAttributeScalar() - Player ({Player}) level is null. Scaling set to x1.0.", player.Name);
            return 1.0f;
        }

        if (monster.Level == null)
        {
            _log.Error("LevelScaling.GetPlayerAttributeScalar() - Monster ({Monster}) level is null. Scaling set to x1.0.", monster.Name);
            return 1.0f;
        }


        var statAtPlayerLevel = GetPlayerAttributeAtLevel(player.Level.Value);
        var statAtMonsterLevel = GetPlayerAttributeAtLevel(monster.Level.Value);

        if (PropertyManager.GetBool("debug_level_scaling_system").Item)
        {
            Console.WriteLine(
                $"\nGetPlayerAttributeScalar(Player {player.Name}, Monster {monster.Name})"
                    + $"\n  statAtPlayerLevel: {statAtPlayerLevel}, statAtMonsterLevel: {statAtMonsterLevel}, scalarMod: {(float)statAtMonsterLevel / statAtPlayerLevel}"
            );
        }

        return (float)statAtMonsterLevel / statAtPlayerLevel;
    }

    public static float GetPlayerAttackSkillScalar(Creature player, Creature monster)
    {
        if (!CanScalePlayer(player, monster))
        {
            return 1.0f;
        }

        if (player.Level == null)
        {
            _log.Error("LevelScaling.GetPlayerAttackSkillScalar() - Player ({Player}) level is null. Scaling set to x1.0.", player.Name);
            return 1.0f;
        }

        if (monster.Level == null)
        {
            _log.Error("LevelScaling.GetPlayerAttackSkillScalar() - Monster ({Monster}) level is null. Scaling set to x1.0.", monster.Name);
            return 1.0f;
        }

        var statAtPlayerLevel = GetPlayerAttackSkillAtLevel(player.Level.Value);
        var statAtMonsterLevel = GetPlayerAttackSkillAtLevel(monster.Level.Value);

        if (PropertyManager.GetBool("debug_level_scaling_system").Item)
        {
            Console.WriteLine(
                $"\nGetPlayerAttackSkillScalar(Player {player.Name}, Monster {monster.Name})"
                    + $"\n  statAtPlayerLevel: {statAtPlayerLevel}, statAtMonsterLevel: {statAtMonsterLevel}, scalarMod: {(float)statAtMonsterLevel / statAtPlayerLevel}"
            );
        }

        return (float)statAtMonsterLevel / statAtPlayerLevel;
    }

    /// <summary>
    /// Returns a player's defense skill scaled down to the monster's level, by subtracting the difference in
    /// average defense skill between the two levels rather than multiplying by their ratio.
    ///
    /// Evade and resist chances only depend on the gap between attack and defense skill (SkillCheck), and the
    /// monster's attack skill isn't scaled. Multiplying shrank a player's above-average defense along with the
    /// rest of the skill -- a level 50 with 300 defense kept only a third of their 120-point advantage in a
    /// level-10 capstone. Subtracting keeps the whole advantage, so above-average defense is worth the same at
    /// every lower level. A player with exactly average defense gets the same result either way.
    /// </summary>
    public static uint GetScaledPlayerDefenseSkill(uint defenseSkill, Creature player, Creature monster)
    {
        if (!CanScalePlayer(player, monster))
        {
            return defenseSkill;
        }

        if (player.Level == null)
        {
            _log.Error("LevelScaling.GetScaledPlayerDefenseSkill() - Player ({Player}) level is null. Scaling skipped.", player.Name);
            return defenseSkill;
        }

        if (monster.Level == null)
        {
            _log.Error("LevelScaling.GetScaledPlayerDefenseSkill() - Monster ({Monster}) level is null. Scaling skipped.", monster.Name);
            return defenseSkill;
        }

        var statAtPlayerLevel = GetPlayerDefenseSkillAtLevel(player.Level.Value);
        var statAtMonsterLevel = GetPlayerDefenseSkillAtLevel(monster.Level.Value);

        var scaledSkill = GetScaledDefenseSkill(defenseSkill, player.Level.Value, monster.Level.Value);

        if (PropertyManager.GetBool("debug_level_scaling_system").Item)
        {
            Console.WriteLine(
                $"\nGetScaledPlayerDefenseSkill(Player {player.Name}, Monster {monster.Name})"
                    + $"\n  statAtPlayerLevel: {statAtPlayerLevel}, statAtMonsterLevel: {statAtMonsterLevel}, defenseSkill: {defenseSkill} -> {scaledSkill}"
            );
        }

        return scaledSkill;
    }

    public static float GetPlayerResistanceScalar(Creature player, Creature monster)
    {
        if (!CanScalePlayer(player, monster))
        {
            return 1.0f;
        }

        if (player.Level == null)
        {
            _log.Error("LevelScaling.GetPlayerResistanceScalar() - Player ({Player}) level is null. Scaling set to x1.0.", player.Name);
            return 1.0f;
        }

        if (monster.Level == null)
        {
            _log.Error("LevelScaling.GetPlayerResistanceScalar() - Monster ({Monster}) level is null. Scaling set to x1.0.", monster.Name);
            return 1.0f;
        }


        var statAtPlayerLevel = GetPlayerResistanceAtLevel(player.Level.Value);
        var statAtMonsterLevel = GetPlayerResistanceAtLevel(monster.Level.Value);

        if (PropertyManager.GetBool("debug_level_scaling_system").Item)
        {
            Console.WriteLine(
                $"\nGetPlayerResistanceScalar(Player {player.Name}, Monster {monster.Name})"
                    + $"\n  statAtPlayerLevel: {statAtPlayerLevel}, statAtMonsterLevel: {statAtMonsterLevel}, scalarMod: {statAtMonsterLevel / statAtPlayerLevel}"
            );
        }

        return statAtMonsterLevel / statAtPlayerLevel;
    }

    public static float GetPlayerBoostSpellScalar(Creature player, Creature monster)
    {
        // in a scaled duel, the lower-level fighter's harms and drains reach the higher one as if they were the same level
        if (IsArenaDuel(player, monster) && CanScalePlayer(monster, player))
        {
            return GetPlayerBoostAtLevel(monster.Level.Value) / GetPlayerBoostAtLevel(player.Level.Value);
        }

        if (!CanScalePlayer(player, monster))
        {
            return 1.0f;
        }

        if (player.Level == null)
        {
            _log.Error("LevelScaling.GetPlayerBoostSpellScalar() - Player ({Player}) level is null. Scaling set to x1.0.", player.Name);
            return 1.0f;
        }

        if (monster.Level == null)
        {
            _log.Error("LevelScaling.GetPlayerBoostSpellScalar() - Monster ({Monster}) level is null. Scaling set to x1.0.", monster.Name);
            return 1.0f;
        }


        var statAtPlayerLevel = GetPlayerBoostAtLevel(player.Level.Value);
        var statAtMonsterLevel = GetPlayerBoostAtLevel(monster.Level.Value);

        if (PropertyManager.GetBool("debug_level_scaling_system").Item)
        {
            Console.WriteLine(
                $"\nGetPlayerBoostSpellScalar(Player {player.Name}, Monster {monster.Name})"
                    + $"\n  statAtPlayerLevel: {statAtPlayerLevel}, statAtMonsterLevel: {statAtMonsterLevel}, scalarMod: {(float)statAtPlayerLevel / statAtMonsterLevel}"
            );
        }

        return (float)statAtMonsterLevel / statAtPlayerLevel;
    }

    /// <summary>
    /// Scales a player's armor/ward mod from their gear level (GetArmorWardGearLevel) to the monster's level. Monster damage is
    /// authored against the target armor (melee) or ward (spells) at the monster's level (TierPower), so armor as far
    /// above or below the target at the player's gear level is worth the same against the monster.
    /// </summary>
    internal static float GetArmorWardModRatio(int playerLevel, int monsterLevel, bool ward = false)
    {
        var gearLevel = GetArmorWardGearLevel(playerLevel, monsterLevel);

        if (ward)
        {
            return SkillFormula.CalcWardMod(TierPower.GetTargetWard(monsterLevel))
                / SkillFormula.CalcWardMod(TierPower.GetTargetWard(gearLevel));
        }

        return SkillFormula.CalcArmorMod(TierPower.GetTargetArmor(monsterLevel))
            / SkillFormula.CalcArmorMod(TierPower.GetTargetArmor(gearLevel));
    }

    /// <summary>
    /// Scales the higher fighter's armor/ward mod to the lower one's level in an arena duel, where both wear the bottom roll of
    /// their level's tier: average gear then takes off exactly as much as the other fighter's does
    /// </summary>
    internal static float GetDuelArmorWardModRatio(int higherLevel, int lowerLevel, bool ward = false)
    {
        var higherGearLevel = TierPower.GetTierStartLevel(higherLevel);
        var lowerGearLevel = TierPower.GetTierStartLevel(lowerLevel);

        if (ward)
        {
            return SkillFormula.CalcWardMod(TierPower.GetReferenceWard(lowerGearLevel))
                / SkillFormula.CalcWardMod(TierPower.GetReferenceWard(higherGearLevel));
        }

        return SkillFormula.CalcArmorMod(TierPower.GetReferenceArmor(lowerGearLevel))
            / SkillFormula.CalcArmorMod(TierPower.GetReferenceArmor(higherGearLevel));
    }

    /// <summary>
    /// Lowers a player's defense by the difference in average defense between their level and the monster's,
    /// so they keep their whole advantage over the average
    /// </summary>
    internal static uint GetScaledDefenseSkill(uint defenseSkill, int playerLevel, int monsterLevel)
    {
        var difference = GetPlayerDefenseSkillAtLevel(playerLevel) - GetPlayerDefenseSkillAtLevel(monsterLevel);

        return (uint)Math.Max(0, (int)defenseSkill - difference);
    }

    // --- Get At-Level Helpers ---
    /// <summary>
    /// The highest level the frigid air's damage is meant for
    /// </summary>
    private const int FrigidDamageLevel = 50;

    /// <summary>
    /// How much harder the frigid air bites a Shrouded player, so it takes the same share of health as at level 50
    /// </summary>
    public static float GetFrigidDamageScalar(int level) =>
        level <= FrigidDamageLevel
            ? 1.0f
            : (float)GetPlayerHealthAtLevel(level) / GetPlayerHealthAtLevel(FrigidDamageLevel);

    internal static int GetPlayerHealthAtLevel(int level)
    {
        GetRangeAndStatWeight(level, out var range, out var statweight, 0.5f);

        var stat =
            (AvgPlayerHealthPerTier[range + 1] - AvgPlayerHealthPerTier[range]) * statweight
            + AvgPlayerHealthPerTier[range];

        return (int)stat;
    }

    internal static int GetPlayerArmorWardAtLevel(int level)
    {
        GetRangeAndStatWeight(level, out var range, out var statweight, 0.0f);

        var stat =
            (AvgPlayerArmorWardPerTier[range + 1] - AvgPlayerArmorWardPerTier[range]) * statweight
            + AvgPlayerArmorWardPerTier[range];

        return (int)stat;
    }

    internal static int GetPlayerAttributeAtLevel(int level)
    {
        GetRangeAndStatWeight(level, out var range, out var statweight, 1.0f);

        var stat =
            (AvgPlayerAttributePerTier[range + 1] - AvgPlayerAttributePerTier[range]) * statweight
            + AvgPlayerAttributePerTier[range];

        return (int)stat;
    }

    internal static int GetPlayerAttackSkillAtLevel(int level)
    {
        GetRangeAndStatWeight(level, out var range, out var statweight, 0.5f);

        var stat =
            (AvgPlayerAttackSkillPerTier[range + 1] - AvgPlayerAttackSkillPerTier[range]) * statweight
            + AvgPlayerAttackSkillPerTier[range];

        return (int)stat;
    }

    internal static int GetPlayerDefenseSkillAtLevel(int level)
    {
        GetRangeAndStatWeight(level, out var range, out var statweight, 0.5f);

        var stat =
            (AvgPlayerDefenseSkillPerTier[range + 1] - AvgPlayerDefenseSkillPerTier[range]) * statweight
            + AvgPlayerDefenseSkillPerTier[range];

        return (int)stat;
    }

    internal static float GetPlayerResistanceAtLevel(int level)
    {
        GetRangeAndStatWeight(level, out var range, out var statweight, 0.0f);

        var stat =
            (AvgPlayerResistancePerTier[range + 1] - AvgPlayerResistancePerTier[range]) * statweight
            + AvgPlayerResistancePerTier[range];

        return stat;
    }

    internal static float GetPlayerBoostAtLevel(int level)
    {
        GetRangeAndStatWeight(level, out var range, out var statweight, 0.0f);

        var stat =
            (AvgPlayerBoostPerTier[range + 1] - AvgPlayerBoostPerTier[range]) * statweight
            + AvgPlayerBoostPerTier[range];

        return stat;
    }

    // monsters are built from these (Creature_ArchetypeSystem), interpolated the same way
    internal static float GetMonsterHealthAtLevel(float level)
    {
        return TierPower.GetMonsterHealth(level);
    }

    internal static float GetMonsterArmorWardAtLevel(float level)
    {
        return TierPower.GetMonsterArmorWard(level);
    }

    private static void GetRangeAndStatWeight(int level, out int range, out float statweight, float scaleWeight = 1.0f)
    {
        // Use scaleWeight mod to account for the fact that player's receive a large jump in stats the moment
        // they equip a new tier of gear. Progression during a tier of gear won't get them close to the next tier's stats.

        switch (level)
        {
            case < 10:
                range = 0;
                statweight = (level - 10.0f) / 9 * scaleWeight;
                break;
            case < 20:
                range = 1;
                statweight = (level - 10.0f) / 10 * scaleWeight;
                break;
            case < 30:
                range = 2;
                statweight = (level - 20.0f) / 10 * scaleWeight;
                break;
            case < 40:
                range = 3;
                statweight = (level - 30.0f) / 10 * scaleWeight;
                break;
            case < 50:
                range = 4;
                statweight = (level - 40.0f) / 10 * scaleWeight;
                break;
            case < 75:
                range = 5;
                statweight = (level - 50.0f) / 25 * scaleWeight;
                break;
            case < 100:
                range = 6;
                statweight = (level - 75.0f) / 25 * scaleWeight;
                break;
            default:
                range = 7;
                statweight = (level - 100.0f) / 26 * scaleWeight;
                break;
        }

        statweight = Math.Min(statweight, 1.0f);
    }

    private static bool CanScalePlayer(Creature player, Creature monster)
    {
        if (player == null || monster == null)
        {
            return false;
        }

        if (player is not Player)
        {
            return false;
        }

        // an arena duel scales the higher-level fighter down to the other one's level, whatever anyone's Shrouding
        if (!IsArenaDuel(player, monster) && !player.EnchantmentManager.HasSpell((uint)SpellId.Shrouded))
        {
            return false;
        }

        if (!player.Level.HasValue || !monster.Level.HasValue)
        {
            return false;
        }

        // Fellowship-required (level-scaled) dungeons require every visitor to be Shrouded (Portal.RequiresShrouded),
        // and scale everyone to the monster's level whichever is higher, so everyone gets the fellowship kill-time and
        // damage targets. Everywhere else, only a higher-level player is scaled down.
        if (monster.CurrentLandblock?.IsFellowshipRequired() != true && player.Level <= monster.Level)
        {
            return false;
        }

        if (monster.Level.Value < MinimumScaledLevel)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// True if these two are fighting each other in an arena duel
    /// </summary>
    public static bool IsArenaDuel(Creature a, Creature b)
    {
        return a is Player playerA && b is Player playerB && ArenaManager.IsDuel(playerA, playerB);
    }

    /// <summary>
    /// Damage one fighter does another in an arena duel. The higher-level fighter does damage as if to someone with their
    /// opponent's average health, and takes it as if they had the average health of their opponent's level: each fighter's
    /// damage is scaled by the average health at the defender's level over the average health at the attacker's.
    /// The higher fighter's damage is also scaled by the weapon power of the lower one's tier over their own (TierPower),
    /// since weapons double every tier. Nothing changes if they are the same level, or the lower one is below
    /// MinimumScaledLevel.
    /// </summary>
    public static float GetDuelDamageScalar(Creature attacker, Creature defender)
    {
        var higher = attacker.Level >= defender.Level ? attacker : defender;
        var lower = higher == attacker ? defender : attacker;

        if (!CanScalePlayer(higher, lower))
        {
            return 1.0f;
        }

        var scalarMod = GetDuelDamageRatio(attacker.Level.Value, defender.Level.Value);

        if (PropertyManager.GetBool("debug_level_scaling_system").Item)
        {
            Console.WriteLine(
                $"\nGetDuelDamageScalar(Attacker {attacker.Name} ({attacker.Level}), Defender {defender.Name} ({defender.Level}))"
                    + $"\n  scalarMod: {scalarMod}"
            );
        }

        return scalarMod;
    }

    /// <summary>
    /// The average player health at the defender's level over the average at the attacker's
    /// </summary>
    internal static float GetDuelHealthRatio(int attackerLevel, int defenderLevel)
    {
        return (float)GetPlayerHealthAtLevel(defenderLevel) / GetPlayerHealthAtLevel(attackerLevel);
    }

    /// <summary>
    /// The health ratio, and for the higher fighter the weapon power of the defender's tier over the attacker's
    /// </summary>
    internal static float GetDuelDamageRatio(int attackerLevel, int defenderLevel)
    {
        var ratio = GetDuelHealthRatio(attackerLevel, defenderLevel);

        if (attackerLevel > defenderLevel)
        {
            ratio *= TierPower.GetWeaponTargetDps(TierPower.GetTierForLevel(defenderLevel))
                / TierPower.GetWeaponTargetDps(TierPower.GetTierForLevel(attackerLevel));
        }

        return ratio;
    }

    public static float GetPlayerBoostHealScalarShroudedUpward(Player caster, Player target)
    {
        if (caster == null || target == null)
        {
            return 1.0f;
        }

        if (caster == target)
        {
            return 1.0f;
        }

        if (!caster.EnchantmentManager.HasSpell((uint)SpellId.Shrouded) || !target.EnchantmentManager.HasSpell((uint)SpellId.Shrouded))
        {
            return 1.0f;
        }

        if (!caster.Level.HasValue || !target.Level.HasValue)
        {
            return 1.0f;
        }

        if (caster.Level.Value >= target.Level.Value)
        {
            return 1.0f;
        }

        var statAtCasterLevel = GetPlayerBoostAtLevel(caster.Level.Value);
        var statAtTargetLevel = GetPlayerBoostAtLevel(target.Level.Value);

        if (PropertyManager.GetBool("debug_level_scaling_system").Item)
        {
            Console.WriteLine(
                $"\nGetPlayerBoostHealScalarShroudedUpward(Caster {caster.Name}, Target {target.Name})"
                    + $"\n  statAtCasterLevel ({caster.Level}): {statAtCasterLevel}, statAtTargetLevel ({target.Level}): {statAtTargetLevel}, scalarMod: {(float)statAtTargetLevel / statAtCasterLevel}"
            );
        }

        return (float)statAtTargetLevel / statAtCasterLevel;
    }

    public static int MaxExposeSpellLevel(Creature target)
    {
        var targetLevel = target.Level;

        switch (targetLevel)
        {
            case < 20: return 1;
            case < 30: return 2;
            case < 40: return 3;
            case < 50: return 4;
            case < 75: return 5;
            case < 100: return 6;
            default: return 7;
        }
    }
}
