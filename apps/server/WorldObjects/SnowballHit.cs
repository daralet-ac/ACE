using System;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.WorldObjects;

/// <summary>
/// A thrown object that does no damage but counts (PropertyBool.HarmlessHit), for the snowball war of the Esper Mountains.
/// A creature with HitsToKnockDown goes down after that many. Give it Invincible as well, and nothing else can hurt it.
/// A player hit by a creature's goes down after three, for ten seconds.
/// </summary>
public static class SnowballHit
{
    public const int PlayerHits = 3;
    public const double PlayerDownSeconds = 10;

    /// <summary>
    /// The local signal the thrower gives when it knocks a player down, for whoever keeps score
    /// </summary>
    public const string PlayerDownSignal = "SnowballPlayerDown";

    public static bool IsHarmless(WorldObject projectile) => projectile.GetProperty(PropertyBool.HarmlessHit) ?? false;

    /// <summary>
    /// Counts a hit. True if it's the one that knocks the target down, and the count starts over.
    /// </summary>
    public static bool Count(ref int hits, int needed)
    {
        if (needed <= 0 || ++hits < needed)
        {
            return false;
        }

        hits = 0;
        return true;
    }

    public static void OnHit(Creature thrower, Creature target)
    {
        if (thrower == null)
        {
            return;
        }

        // the target may tick on another thread than the snowball
        target.EnqueueAction(new ActionEventDelegate(() => HandleHit(thrower, target)));
    }

    private static void HandleHit(Creature thrower, Creature target)
    {
        if (target.IsDead)
        {
            return;
        }

        target.EnqueueBroadcast(new GameMessageSound(target.Guid, Sound.Collision, 1.0f));

        if (target is Player player)
        {
            if (thrower is not Player)
            {
                HitPlayer(thrower, player);
            }

            return;
        }

        if (Count(ref target.SnowballHits, target.GetProperty(PropertyInt.HitsToKnockDown) ?? 0))
        {
            target.KnockOut(thrower);
        }
    }

    private static void HitPlayer(Creature thrower, Player player)
    {
        // staff and a delayed logoff freeze players too
        if ((player.IsFrozen ?? false) || !Count(ref player.SnowballHits, PlayerHits))
        {
            return;
        }

        player.IsFrozen = true;
        player.EnqueueBroadcastPhysicsState();
        player.Session?.Network.EnqueueSend(
            new GameMessageSystemChat($"{thrower.Name} buries you in snow! You dig yourself out.", ChatMessageType.Broadcast)
        );

        thrower.EnqueueAction(
            new ActionEventDelegate(() => thrower.CurrentLandblock?.EmitSignal(thrower, PlayerDownSignal))
        );

        var actionChain = new ActionChain();
        actionChain.AddDelaySeconds(PlayerDownSeconds);
        actionChain.AddAction(
            player,
            () =>
            {
                if (player.IsAdminFrozen || player.PKLogout)
                {
                    return;
                }

                player.IsFrozen = false;
                player.EnqueueBroadcastPhysicsState();
            }
        );
        actionChain.EnqueueChain();
    }
}

partial class Creature
{
    /// <summary>
    /// Snowballs that hit since the last knockdown
    /// </summary>
    internal int SnowballHits;

    /// <summary>
    /// Kills this creature as if the attacker had done all the damage
    /// </summary>
    internal void KnockOut(Creature attacker)
    {
        DamageHistory.Add(attacker, DamageType.Bludgeon, Math.Max(1, Health.Current));
        UpdateVital(Health, 0);

        OnDeath(DamageHistory.LastDamager, DamageType.Bludgeon);
        Die();
    }
}
