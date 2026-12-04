using System;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Factories;

namespace ACE.Server.WorldObjects;

partial class WorldObject
{
    /// <summary>
    /// After a spell damages a creature's health: the target's cloak may proc its spell, and the target's damage emotes run.
    /// Both wait a tick, so they come after the damage messages.
    /// </summary>
    private void ScheduleSpellDamageReactions(
        Creature targetCreature,
        Creature attacker,
        WorldObject equippedCloak,
        float damagePercent
    )
    {
        if (equippedCloak != null && Cloak.HasProcSpell(equippedCloak))
        {
            var actionChain = new ActionChain();
            actionChain.AddDelayForOneTick();
            actionChain.AddAction(this, () => Cloak.TryProcSpell(targetCreature, this, equippedCloak, damagePercent));
            actionChain.EnqueueChain();
        }

        var emoteChain = new ActionChain();
        emoteChain.AddDelayForOneTick();
        emoteChain.AddAction(targetCreature, () => targetCreature.EmoteManager.OnDamage(attacker));
        emoteChain.EnqueueChain();
    }

    protected static void HandlePostDamageRatingEffects(
        Creature target,
        float damage,
        Player sourcePlayer,
        Player targetPlayer,
        Creature sourceCreature,
        Spell spell,
        ProjectileSpellType projectileSpellType
    )
    {
        if (sourcePlayer != null)
        {
            Jewel.HandleCasterAttackerRampingQuestStamps(sourcePlayer, target, spell, projectileSpellType);
            Jewel.HandlePlayerAttackerBonuses(sourcePlayer, target, damage, spell.DamageType);
        }

        if (targetPlayer != null)
        {
            Jewel.HandleCasterDefenderRampingQuestStamps(targetPlayer, sourceCreature);
            Jewel.HandlePlayerDefenderBonuses(targetPlayer, sourceCreature, damage);
        }
    }

    private static void HandlePostHealRatingEffects(Player sourcePlayer, Player targetPlayer)
    {
        if (sourcePlayer != null && targetPlayer != null)
        {
            Jewel.HandlePlayerHealerBonuses(sourcePlayer, targetPlayer);
        }
    }

    private static void ResetRatingElementalistQuestStamps(Player player)
    {
        // JEWEL - Elementalist Reset
        if (player != null)
        {
            if (player.QuestManager.HasQuest($"{player.Name},Elementalist"))
            {
                player.QuestManager.Erase($"{player.Name},Elementalist");
            }
        }
    }

    /// <summary>
    /// COMBAT ABILITY - Overload: Increased effectiveness up to 20% with Overload Charged stacks, by up to 100% with Overload Discharge
    /// </summary>
    internal static float CheckForCombatAbilityOverloadDamageMod(Player player)
    {
        return player switch
        {
            { OverloadDischargeIsActive: true } => 1.0f + player.DischargeLevel,
            { OverloadStanceIsActive: true } => 1.0f + player.ManaChargeMeter * 0.2f,
            _ => 1.0f
        };
    }

    /// <summary>
    /// COMBAT ABILITY - Battery: Reduced effectiveness up to 10% with Battery Charged stacks
    /// </summary>
    internal static float CheckForCombatAbilityBatteryDamageMod(Player player)
    {
        return player is { BatteryStanceIsActive: true } ? 1.0f - player.ManaChargeMeter * 0.1f : 1.0f;
    }

    /// <summary>
    /// The damage bonus from the fellowship leader's dungeon mod (Landblock.GetLandblockLethalityMod) for a spell cast by this object.
    /// Only for the dungeon's traps and the creatures the archetype system doesn't scale: archetype creatures get the bonus
    /// through their lethality (Creature.ApplyDungeonMods), and players and their pets never get it, since the mod makes the
    /// dungeon's enemies stronger, not the fellowship.
    /// </summary>
    public float GetLandblockLethalitySpellMod()
    {
        if (this is Player or CombatPet or Creature { ArchetypeSystemApplies: true } || CurrentLandblock is null)
        {
            return 1.0f;
        }

        return 1.0f + (float)CurrentLandblock.GetLandblockLethalityMod();
    }

    /// <summary>
    /// Checks for death from a boost / transfer spell
    /// </summary>
    private static void HandleBoostTransferDeath(Creature caster, Creature target)
    {
        if (caster is { IsDead: true })
        {
            caster.OnDeath(caster.DamageHistory.LastDamager, DamageType.Health, false);
            caster.Die();
        }

        if (target is { IsDead: true } && target != caster)
        {
            target.OnDeath(target.DamageHistory.LastDamager, DamageType.Health, false);
            target.Die();
        }
    }

    /// <summary>
    /// What a caster's damaging spell does to the target's ward: penetration from the higher of the caster's and the
    /// weapon's Ward Cleaving, the weapon's Ward Rending (scaled by the caster's skill in the spell's school) and
    /// SPEC BONUS - War Magic (Orb), and RATING - WardPen
    /// </summary>
    internal static WardPenetration GetSpellWardPenetration(Creature caster, WorldObject weapon, Spell spell)
    {
        var sourcePlayer = caster as Player;

        var penetration = 0.0f;

        if (sourcePlayer != null)
        {
            penetration += 1.0f - sourcePlayer.GetIgnoreWardMod(weapon);
        }

        if (caster != null && weapon != null && weapon.HasImbuedEffect(ImbuedEffectType.WardRending))
        {
            penetration += GetWardRendingMod(caster.GetCreatureSkill(spell.School));
        }

        penetration += CheckForWarSpecWardPenBonus(sourcePlayer, weapon);

        var ratingMod = 1.0f - Jewel.GetJewelEffectMod(sourcePlayer, PropertyInt.GearWardPen, "WardPen");

        return new WardPenetration(penetration, ratingMod);
    }

    /// <summary>
    /// SKILL BONUS - Perception: a player's harm or drain rolls Perception against the target's Deception once per cast,
    /// for the ward penetration part of PerceptionHitBonus (these spells can't critically hit)
    /// </summary>
    internal static WardPenetration AddPerceptionWardPenetration(WardPenetration wardPenetration, Creature caster, WorldObject target)
    {
        if (caster is not Player player)
        {
            return wardPenetration;
        }

        var bonus = player.RollPerceptionHitBonus(target);

        return wardPenetration with { Penetration = wardPenetration.Penetration + bonus.Penetration };
    }

    /// <summary>
    /// SPEC BONUS - War Magic (Orb): +10% ward penetration (additively).
    /// </summary>
    private static float CheckForWarSpecWardPenBonus(Player sourcePlayer, WorldObject weapon)
    {
        if (sourcePlayer == null || weapon == null)
        {
            return 0.0f;
        }

        if (
            weapon.WeaponSkill == Skill.WarMagic
            && sourcePlayer.GetCreatureSkill(Skill.WarMagic).AdvancementClass == SkillAdvancementClass.Specialized
            && LootGenerationFactory.GetCasterSubType(weapon) == 0
        )
        {
            return 0.1f;
        }

        return 0.0f;
    }

    public float GetWardMod(Creature caster, Creature target, WardPenetration wardPenetration)
    {
        // ward penetration scales with the target's ward before buffs and debuffs
        var baseWardLevel = target.GetWardLevel();

        var wardLevel = baseWardLevel + target.EnchantmentManager.GetWardAdditiveMod();

        if (caster is Player)
        {
            wardLevel = Convert.ToInt32(wardLevel * LevelScaling.GetMonsterArmorWardScalar(caster, target));
        }

        var wardBuffDebuffMod = target.EnchantmentManager.GetWardMultiplicativeMod();

        var effectiveWard = wardLevel * wardPenetration.RatingMod * wardBuffDebuffMod;

        if (wardPenetration.Penetration > 0 && effectiveWard > 0)
        {
            effectiveWard *= ArmorPenetration.GetArmorRemaining(
                wardPenetration.Penetration,
                baseWardLevel,
                ArmorPenetration.GetReferenceWard(target),
                effectiveWard,
                SkillFormula.WardMod
            );
        }

        var wardMod = SkillFormula.CalcWardMod(effectiveWard);

        // level scaling scales the mitigation, not the ward level -- see LevelScaling.GetPlayerArmorWardModScalar().
        // A player caster only scales it in a scaled arena duel, where the higher fighter's ward counts as at the other's level
        if (target is Player && (caster is not Player || LevelScaling.IsScaledDuel(target, caster)))
        {
            wardMod *= LevelScaling.GetPlayerArmorWardModScalar(target, caster, ward: true);
        }

        return wardMod;
    }
}
