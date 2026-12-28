using System;
using ACE.Common;
using ACE.DatLoader;
using ACE.DatLoader.FileTypes;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.WorldObjects;

/// <summary>
/// A thrown object that does no damage but counts (PropertyBool.HarmlessHit), for the snowball war of the Esper Mountains.
/// A creature with HitsToKnockDown goes down after that many. Give it Invincible as well, and nothing else can hurt it.
/// A player hit by a creature's falls down after three, for ten seconds.
/// </summary>
public static class SnowballHit
{
    public const int PlayerHits = 3;
    public const double PlayerDownSeconds = 10;

    /// <summary>
    /// How long hits on a player don't count after getting up, so they get to throw something before they go down again
    /// </summary>
    public const double PlayerSafeSeconds = 5;

    /// <summary>
    /// The local signal the thrower gives when it knocks a player down, for whoever keeps score
    /// </summary>
    public const string PlayerDownSignal = "SnowballPlayerDown";

    /// <summary>
    /// The quest of a player who has joined the war. It runs out by itself. Snowballs don't bother anyone who only walks by
    /// </summary>
    public const string JoinedQuest = "EsperGrudgeJoined";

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

    private static bool HasJoined(Player player) =>
        player.QuestManager.HasQuest(JoinedQuest) && !player.QuestManager.CanSolve(JoinedQuest);

    private static void HitPlayer(Creature thrower, Player player)
    {
        // staff and a delayed logoff freeze players too
        if (
            !HasJoined(player)
            || player.IsInDeathProcess
            || player.IsDownInSnow
            || (player.IsFrozen ?? false)
            || Time.GetUnixTime() < player.SafeFromSnowUntil
            || !Count(ref player.SnowballHits, PlayerHits)
        )
        {
            return;
        }

        player.FallInSnow(PlayerDownSeconds);
        player.Session?.Network.EnqueueSend(
            new GameMessageSystemChat(
                $"{thrower.Name} buries you in snow! You dig yourself out.",
                ChatMessageType.Broadcast
            )
        );

        thrower.EnqueueAction(
            new ActionEventDelegate(() => thrower.CurrentLandblock?.EmitSignal(thrower, PlayerDownSignal))
        );
    }
}

partial class Player
{
    /// <summary>
    /// Knocked down by snowballs, until they get up by themselves
    /// </summary>
    internal bool IsDownInSnow { get; private set; }

    /// <summary>
    /// When snowballs count against the player again (SnowballHit.PlayerSafeSeconds after getting up)
    /// </summary>
    internal double SafeFromSnowUntil { get; private set; }

    /// <summary>
    /// The player falls as if they had died, lies there, and gets up. Nothing else about dying happens to them.
    /// </summary>
    internal void FallInSnow(double seconds)
    {
        var stance = CurrentMotionState?.Stance ?? MotionStance.NonCombat;

        IsDownInSnow = true;
        IsBusy = true;

        EnqueueBroadcastMotion(new Motion(MotionStance.NonCombat, MotionCommand.Dead));

        // frozen things don't move at all, so that has to wait until they have finished falling
        var fallSeconds = Math.Min(
            DatManager.PortalDat.ReadFromDat<MotionTable>(MotionTableId).GetAnimationLength(MotionCommand.Dead),
            seconds
        );

        var actionChain = new ActionChain();
        actionChain.AddDelaySeconds(fallSeconds);
        actionChain.AddAction(this, () => HoldInSnow(true));
        actionChain.AddDelaySeconds(seconds - fallSeconds);
        actionChain.AddAction(
            this,
            () =>
            {
                HoldInSnow(false);
                IsDownInSnow = false;
                SafeFromSnowUntil = Time.GetUnixTime() + SnowballHit.PlayerSafeSeconds;

                // dying for real, or logging off, has taken over
                if (IsInDeathProcess || IsLoggingOut || PKLogout)
                {
                    return;
                }

                IsBusy = false;
                EnqueueBroadcastMotion(new Motion(stance, MotionCommand.Ready));
            }
        );
        actionChain.EnqueueChain();
    }

    private void HoldInSnow(bool hold)
    {
        if (IsAdminFrozen || PKLogout || IsLoggingOut || (hold && IsInDeathProcess))
        {
            return;
        }

        IsFrozen = hold;
        EnqueueBroadcastPhysicsState();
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
