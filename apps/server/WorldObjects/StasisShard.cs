using System;
using ACE.Common;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Models;
using ACE.Server.Arena;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Managers;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.WorldObjects;

/// <summary>
/// A Stasis Shard of the Esper Mountains: it fully recharges a sigil trinket, worn or held, away from any menhir ring. The
/// trinket keeps the ring bonus it has. Better trinkets take more. Not in a fight or an arena match.
/// </summary>
public class StasisShard : Stackable
{
    /// <summary>
    /// A new biota be created taking all of its values from weenie.
    /// </summary>
    public StasisShard(Weenie weenie, ObjectGuid guid)
        : base(weenie, guid) { }

    /// <summary>
    /// Restore a WorldObject from the database.
    /// </summary>
    public StasisShard(Biota biota)
        : base(biota) { }

    /// <summary>
    /// How long after giving or taking an attack a player is still in a fight
    /// </summary>
    public const double FightSeconds = 10;

    /// <summary>
    /// How many a trinket of this color takes: blue 1, yellow 2, red 4
    /// </summary>
    public static int GetCost(int? sigilTrinketColor) =>
        (SigilTrinketColor)(sigilTrinketColor ?? 0) switch
        {
            SigilTrinketColor.Blue => 1,
            SigilTrinketColor.Yellow => 2,
            _ => 4,
        };

    /// <summary>
    /// Why this can't be recharged, or null if it can
    /// </summary>
    public static string GetTargetError(WorldObject target, int shards)
    {
        if (target is not SigilTrinket trinket)
        {
            return "A Stasis Shard can only be used on a sigil trinket.";
        }

        if ((trinket.Structure ?? 0) >= (trinket.MaxStructure ?? 0))
        {
            return $"The {trinket.NameWithMaterial} is already fully charged.";
        }

        var cost = GetCost(trinket.SigilTrinketColor);

        return shards < cost ? $"The {trinket.NameWithMaterial} takes {GetAmountText(cost)}, in one stack." : null;
    }

    public static bool IsFighting(double now, double lastAttack, double lastAttackReceived) =>
        now - Math.Max(lastAttack, lastAttackReceived) < FightSeconds;

    private static string GetAmountText(int amount) => amount == 1 ? "1 Stasis Shard" : $"{amount} Stasis Shards";

    private static string GetError(Player player, WorldObject source, WorldObject target)
    {
        if (ArenaManager.IsDefeatNotDeath(player))
        {
            return "You can't use a Stasis Shard in an arena match.";
        }

        if (IsFighting(Time.GetUnixTime(), player.LastAttackTime, player.LastAttackReceivedTime))
        {
            return $"You can't use a Stasis Shard if you have attacked, or been attacked, within the last {FightSeconds} seconds.";
        }

        var error = GetTargetError(target, source.StackSize ?? 1);

        if (error != null)
        {
            return error;
        }

        // the same as at a menhir ring
        return
            target.WieldSkillType != null
            && player.GetCreatureSkill((Skill)target.WieldSkillType).AdvancementClass < SkillAdvancementClass.Trained
            ? $"You aren't trained in the skill the {target.NameWithMaterial} needs."
            : null;
    }

    public override void HandleActionUseOnTarget(Player player, WorldObject target)
    {
        UseObjectOnTarget(player, this, target);
    }

    private static bool CanReach(Player player, WorldObject source, WorldObject target) =>
        player.FindObject(source.Guid.Full, Player.SearchLocations.MyInventory) != null
        && player.FindObject(target.Guid.Full, Player.SearchLocations.MyInventory | Player.SearchLocations.MyEquippedItems) != null;

    public static void UseObjectOnTarget(Player player, WorldObject source, WorldObject target, bool confirmed = false)
    {
        if (player.IsBusy)
        {
            player.SendUseDoneEvent(WeenieError.YoureTooBusy);
            return;
        }

        if (!CanReach(player, source, target))
        {
            player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
            return;
        }

        var error = GetError(player, source, target);

        if (error != null)
        {
            player.Session.Network.EnqueueSend(new GameMessageSystemChat(error, ChatMessageType.Craft));
            player.SendUseDoneEvent();
            return;
        }

        if (!confirmed)
        {
            var amount = GetAmountText(GetCost(((SigilTrinket)target).SigilTrinketColor));
            var question =
                $"Recharge the {target.NameWithMaterial} with {amount}? It has {target.Structure ?? 0} of {target.MaxStructure} uses left. It keeps its menhir ring bonus.";

            if (
                !player.ConfirmationManager.EnqueueSend(
                    new Confirmation_CraftInteration(player.Guid, source.Guid, target.Guid),
                    question
                )
            )
            {
                player.SendUseDoneEvent(WeenieError.ConfirmationInProgress);
            }
            else
            {
                player.SendUseDoneEvent();
            }

            return;
        }

        var actionChain = new ActionChain();
        var animTime = 0.0f;

        player.IsBusy = true;

        if (player.CombatMode != CombatMode.NonCombat)
        {
            var stanceTime = player.SetCombatMode(CombatMode.NonCombat);
            actionChain.AddDelaySeconds(stanceTime);

            animTime += stanceTime;
        }

        animTime += player.EnqueueMotion(actionChain, MotionCommand.ClapHands);

        actionChain.AddAction(player, () => Recharge(player, source, target));

        player.EnqueueMotion(actionChain, MotionCommand.Ready);

        actionChain.AddAction(
            player,
            () =>
            {
                // ends the use on the client, or its cursor stays in the hourglass
                player.SendUseDoneEvent();
                player.IsBusy = false;
            }
        );

        actionChain.EnqueueChain();

        player.NextUseTime = DateTime.UtcNow.AddSeconds(animTime);
    }

    private static void Recharge(Player player, WorldObject source, WorldObject target)
    {
        // either could have been dropped or traded during the motion, or a fight begun
        if (!CanReach(player, source, target))
        {
            return;
        }

        var error = GetError(player, source, target);

        if (error != null)
        {
            player.Session.Network.EnqueueSend(new GameMessageSystemChat(error, ChatMessageType.Craft));
            return;
        }

        var trinket = (SigilTrinket)target;

        if (!player.TryConsumeFromInventoryWithNetworking(source, GetCost(trinket.SigilTrinketColor)))
        {
            return;
        }

        trinket.RechargeFully(player);

        player.EnqueueBroadcast(new GameMessageScript(player.Guid, PlayScript.RestrictionEffectBlue));
        player.Session.Network.EnqueueSend(
            new GameMessageSystemChat(
                $"The shard returns the {trinket.NameWithMaterial} to the moment it was full. It is fully charged.",
                ChatMessageType.Magic
            )
        );
    }
}
