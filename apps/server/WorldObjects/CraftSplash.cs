using System;
using System.Collections.Generic;
using ACE.Entity.Enum;

namespace ACE.Server.WorldObjects;

/// <summary>
/// Splash damage from a crafted effect (Volatile Oil): the monsters near a target, and damage dealt to them through the
/// normal damage path. Monsters only: splash never hits players.
/// </summary>
public static class CraftSplash
{
    /// <summary>
    /// True if the player can attack the creature
    /// </summary>
    public static bool CanHit(Player player, Creature creature)
    {
        if (creature.IsDead || creature.Teleporting || creature is CombatPet)
        {
            return false;
        }

        if (!creature.Attackable && creature.TargetingTactic == TargetingTactic.None)
        {
            return false;
        }

        if (creature.Translucency == 1.0 || creature.Visibility == true)
        {
            return false;
        }

        return player.CheckPKStatusVsTarget(creature, null) == null;
    }

    /// <summary>
    /// The other monsters the player can see and attack within radius of center
    /// </summary>
    public static List<Creature> GetSplashTargets(Player player, Creature center, float radius)
    {
        var targets = new List<Creature>();

        if (center.PhysicsObj == null || player.PhysicsObj == null)
        {
            return targets;
        }

        // visible objects are only maintained for players, so search the player's view, not the target's
        var visible = player.PhysicsObj.ObjMaint.GetVisibleObjectsValuesWhere(o => o.WeenieObj.WorldObject != null);

        foreach (var obj in visible)
        {
            if (obj.WeenieObj.WorldObject is not Creature creature || creature == center || creature is Player)
            {
                continue;
            }

            if (!CanHit(player, creature))
            {
                continue;
            }

            if (center.GetCylinderDistance(creature) > radius)
            {
                continue;
            }

            targets.Add(creature);
        }

        return targets;
    }

    /// <summary>
    /// Deals the damage, after the target's resistance to the element, through the normal damage path
    /// </summary>
    /// <returns>The damage dealt</returns>
    public static int Hit(Player player, Creature target, DamageType damageType, float damage, CombatType combatType = CombatType.Missile)
    {
        if (target.IsDead || target.Invincible)
        {
            return 0;
        }

        var amount = Math.Max(0.0f, damage * target.GetResistanceMod(damageType, player, null));

        target.OnAttackReceived(player, combatType, false, false);

        if (target.IsMonster)
        {
            var threat = amount / Math.Max(1.0f, target.GetCreatureAvgTierHealth()) * 1000;

            target.IncreaseTargetThreatLevel(player, (int)threat);
        }

        var dealt = (int)target.TakeDamage(player, damageType, amount);

        if (!target.IsDead)
        {
            target.EmoteManager.OnDamage(player);
        }

        return dealt;
    }
}
