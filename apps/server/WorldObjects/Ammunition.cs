using System;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.WorldObjects;

public class Ammunition : Stackable
{
    /// <summary>
    /// A new biota be created taking all of its values from weenie.
    /// </summary>
    public Ammunition(Weenie weenie, ObjectGuid guid)
        : base(weenie, guid)
    {
        SetEphemeralValues();
    }

    /// <summary>
    /// Restore a WorldObject from the database.
    /// </summary>
    public Ammunition(Biota biota)
        : base(biota)
    {
        SetEphemeralValues();
    }

    private void SetEphemeralValues() { }

    public override void OnCollideObject(WorldObject target)
    {
        ProjectileCollisionHelper.OnCollideObject(this, target);
    }

    public override void OnCollideEnvironment()
    {
        ProjectileCollisionHelper.OnCollideEnvironment(this);
    }

    public override void ActOnUse(WorldObject wo)
    {
        // Do nothing
    }

    public static void HandleAmmoSharpening(Player player, WorldObject source, WorldObject target)
    {
        var targetAmmo = target as Ammunition;
        if (targetAmmo is null)
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"{target.Name} is not a type of ammunition.",
                    ChatMessageType.Craft
                )
            );

            return;
        }

        var woodworking = player.GetCreatureSkill(Skill.Woodworking);
        var playerskill = (int)woodworking.Current;
        var difficulty = GetSharpenDifficulty(target.WieldDifficulty ?? 0);

        if (playerskill < difficulty)
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"You are not skilled enough with Woodworking to sharpen the {target.Name}.",
                    ChatMessageType.Craft
                )
            );
        }
        else
        {
            var maxUses = GetMaxEffectUses(target);

            // ammo that is still sharp can be sharpened again, but pays nothing
            if (!(target.GetProperty(PropertyInt.AmmoEffectUsesRemaining) > 0))
            {
                Player.TryAwardCraftingXp(
                    player,
                    woodworking,
                    Skill.Woodworking,
                    difficulty,
                    bonusMod: CraftingXp.SharpenMod
                );
            }

            target.SetProperty(PropertyInt.AmmoEffect, (int)WorldObjects.AmmoEffect.Sharpened);
            target.SetProperty(PropertyInt.AmmoEffectUsesRemaining, maxUses);
        }
    }

    /// <summary>
    /// How many shots a craft on a stack of ammo lasts
    /// </summary>
    private static int GetMaxEffectUses(WorldObject ammo)
    {
        return ammo.AmmoType is ACE.Entity.Enum.AmmoType.Arrow ? 1000 : 500;
    }

    /// <summary>
    /// The share of a stack's crafted shots that goes with the part of it being moved, rounded up
    /// </summary>
    public static int GetMovedEffectUses(int uses, int stackSize, int amount)
    {
        if (uses <= 0 || amount <= 0 || stackSize <= 0)
        {
            return 0;
        }

        return amount >= stackSize ? uses : (int)(((long)uses * amount + stackSize - 1) / stackSize);
    }

    /// <summary>
    /// Sharpened, barbed or fletched shots go with their ammo when part of a stack (stackSize before the move) is split off
    /// or merged into another. Ammo that already has a different craft keeps its own.
    /// </summary>
    public static void MoveEffect(WorldObject from, WorldObject to, int stackSize, int amount)
    {
        if (from is not Ammunition { AmmoEffectUsesRemaining: > 0 } source || to is not Ammunition dest)
        {
            return;
        }

        var uses = source.AmmoEffectUsesRemaining.Value;
        var moved = GetMovedEffectUses(uses, stackSize, amount);

        // a stack that moved whole is gone
        if (amount < stackSize)
        {
            source.AmmoEffectUsesRemaining = uses > moved ? uses - moved : null;
        }

        var destUses = dest.AmmoEffectUsesRemaining ?? 0;

        if (destUses > 0 && dest.AmmoEffect != source.AmmoEffect)
        {
            return;
        }

        dest.AmmoEffect = source.AmmoEffect;
        dest.AmmoEffectUsesRemaining = Math.Min(destUses + moved, GetMaxEffectUses(dest));
    }

    private static int GetSharpenDifficulty(int targetWieldDifficulty)
    {
        switch (targetWieldDifficulty)
        {
            case 270: return 175;
            case 250: return 150;
            case 230: return 130;
            case 215: return 115;
            case 200: return 100;
            case 175: return 75;
            case 125: return 25;
            default: return 0;
        }
    }

    public int? AmmoEffectUsesRemaining
    {
        get => GetProperty(PropertyInt.AmmoEffectUsesRemaining);
        set
        {
            if (!value.HasValue)
            {
                RemoveProperty(PropertyInt.AmmoEffectUsesRemaining);
            }
            else
            {
                SetProperty(PropertyInt.AmmoEffectUsesRemaining, value.Value);
            }
        }
    }

    public int? AmmoEffect
    {
        get => GetProperty(PropertyInt.AmmoEffect);
        set
        {
            if (!value.HasValue)
            {
                RemoveProperty(PropertyInt.AmmoEffect);
            }
            else
            {
                SetProperty(PropertyInt.AmmoEffect, value.Value);
            }
        }
    }
}

public enum AmmoEffect
{
    Sharpened = 0,

    /// <summary>
    /// Barbed Arrowheads (Woodworking): hits sometimes make the target bleed
    /// </summary>
    Barbed = 1,

    /// <summary>
    /// Flight Feathers (Woodworking): more missile attack skill
    /// </summary>
    Fletched = 2,
}
