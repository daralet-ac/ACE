using System;
using System.Collections.Generic;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.WorldObjects;

public class Food : Stackable
{
    /// <summary>
    /// A new biota be created taking all of its values from weenie.
    /// </summary>
    public Food(Weenie weenie, ObjectGuid guid)
        : base(weenie, guid)
    {
        SetEphemeralValues();
    }

    /// <summary>
    /// Restore a WorldObject from the database.
    /// </summary>
    public Food(Biota biota)
        : base(biota)
    {
        SetEphemeralValues();
    }

    private void SetEphemeralValues()
    {
        ObjectDescriptionFlags |= ObjectDescriptionFlag.Food;

        if (SpellDID == null || SpellDID == 0)
        {
            var derivedSpellId = TrophyEssence.GetSpellIdForOutputWcid(WeenieClassId);
            if (derivedSpellId != null)
            {
                SpellDID = derivedSpellId;
            }
        }

        if ((Spell2 == null || Spell2 == 0) && CooldownId == null)
        {
            CooldownDuration = 300;
            if (ItemType == ItemType.Food)
            {
                CooldownId = 10076;
            }
            else if (ItemType == ItemType.Misc)
            {
                CooldownId = 10077;
            }
        }
    }


    /// <summary>
    /// This is raised by Player.HandleActionUseItem.<para />
    /// The item should be in the players possession.
    /// </summary>
    public override void ActOnUse(WorldObject activator)
    {
        if (!(activator is Player player))
        {
            return;
        }

        if (player.IsBusy || player.Teleporting || player.suicideInProgress)
        {
            player.SendWeenieError(WeenieError.YoureTooBusy);
            return;
        }

        if (player.IsJumping)
        {
            player.SendWeenieError(WeenieError.YouCantDoThatWhileInTheAir);
            return;
        }

        var motionCommand = GetUseSound() == Sound.Eat1 ? MotionCommand.Eat : MotionCommand.Drink;

        player.ApplyConsumable(motionCommand, () => ApplyConsumable(player));
    }

    /// <summary>
    /// Applies the boost from the consumable, broadcasts the sound,
    /// sends message to player, and consumes from inventory
    /// </summary>
    public void ApplyConsumable(Player player)
    {
        if (player.IsDead)
        {
            return;
        }

        // verify item is still valid
        if (player.FindObject(Guid.Full, Player.SearchLocations.MyInventory) == null)
        {
            //player.SendWeenieError(WeenieError.ObjectGone);   // results in 'Unable to move object!' transient error
            player.SendTransientError($"Cannot find the {Name}"); // custom message
            return;
        }

        // trying to use a dispel potion while pk timer is active
        // send error message and cancel - do not consume item
        if (SpellDID != null)
        {
            var spell = new Spell(SpellDID.Value);

            if (spell.MetaSpellType == SpellType.Dispel && !VerifyDispelPkStatus(this, player))
            {
                return;
            }
        }

        if (BoosterEnum != PropertyAttribute2nd.Undef)
        {
            BoostVital(player);
        }

        if (SpellDID != null || Spell2 != null)
        {
            TryDispelPreviousLongEssenceBuff(player);
        }

        if (SpellDID != null)
        {
            CastSpell(player);
        }

        if (Spell2 != null && Spell2 != 0)
        {
            CastAddedSpell(player);
        }

        var soundEvent = new GameMessageSound(player.Guid, GetUseSound(), 1.0f);
        player.EnqueueBroadcast(soundEvent);

        if (!UnlimitedUse)
        {
            player.TryConsumeFromInventoryWithNetworking(this, 1);
        }
    }

    public void BoostVital(Player player)
    {
        var vital = player.GetCreatureVital(BoosterEnum);

        if (vital == null)
        {
            player.Session.Network.EnqueueSend(
                new GameMessageSystemChat(
                    $"{Name} ({Guid}) contains invalid vital {BoosterEnum}",
                    ChatMessageType.Broadcast
                )
            );
            return;
        }

        // only apply to restoration food?
        var ratingMod = BoostValue > 0 ? player.GetHealingRatingMod() : 1.0f;

        var boostValue = (int)Math.Round(BoostValue * ratingMod);

        var vitalChange = (uint)Math.Abs(player.UpdateVitalDelta(vital, boostValue));

        if (BoosterEnum == PropertyAttribute2nd.Health)
        {
            if (BoostValue >= 0)
            {
                player.DamageHistory.OnHeal(vitalChange);
            }
            else
            {
                player.DamageHistory.Add(this, DamageType.Health, vitalChange);
            }
        }

        var verb = BoostValue >= 0 ? "restores" : "takes";

        player.Session.Network.EnqueueSend(
            new GameMessageSystemChat(
                $"The {Name} {verb} {vitalChange} points of your {BoosterEnum}.",
                ChatMessageType.Broadcast
            )
        );

        if (player.IsDead)
        {
            player.OnDeath(player.DamageHistory.LastDamager, DamageType.Health, false);
            player.Die();
        }
    }

    /// <summary>
    /// Before applying a Long-effect essence buff, dispels any previously active Long buff
    /// of the same category (cooking or alchemy) so only one can be active at a time.
    /// Short-effect items (CooldownId set) are excluded.
    /// </summary>
    private void TryDispelPreviousLongEssenceBuff(Player player)
    {
        if (CooldownId != null && CooldownId != 0)
        {
            return;
        }
        
        HashSet<uint> spellIds;
        // Long-effect foods and potions: the base consumables of every grade and their essence variants
        if (TrophyEssence.IsCookConsumable(WeenieClassId))
        {
            spellIds = TrophyEssence.AllCookFoodSpellIds;
        }
        else if (TrophyEssence.IsAlchConsumable(WeenieClassId))
        {
            spellIds = TrophyEssence.AllAlchPotionSpellIds;
        }
        else
        {
            return;
        }

        var all = player.Biota.PropertiesEnchantmentRegistry.Clone(player.BiotaDatabaseLock);
        var toDispel = new List<PropertiesEnchantmentRegistry>();

        foreach (var enchantment in all)
        {
            if (spellIds.Contains((uint)enchantment.SpellId))
            {
                toDispel.Add(enchantment);
            }
        }

        if (toDispel.Count > 0)
        {
            player.EnchantmentManager.Dispel(toDispel);
        }
    }

    /// <summary>
    /// The hour-long foods and potions, the ones without a cooldown (see TryDispelPreviousLongEssenceBuff)
    /// </summary>
    public bool IsLongBuffConsumable =>
        CooldownId is null or 0
        && (TrophyEssence.IsCookConsumable(WeenieClassId) || TrophyEssence.IsAlchConsumable(WeenieClassId));

    /// <summary>
    /// Afterglow (Fire Opal on jewelry) makes the hour-long buffs last longer
    /// </summary>
    private float GetSpellDurationMod(Player player)
    {
        return IsLongBuffConsumable && JewelryImbues.IsWearing(player, JewelryImbue.Afterglow)
            ? JewelryImbues.AfterglowDurationMod
            : 1.0f;
    }

    public void CastSpell(Player player)
    {
        var spell = new Spell(SpellDID.Value) { SpellDurationMod = GetSpellDurationMod(player) };

        if (spell.NotFound)
        {
            if (spell._spellBase != null)
            {
                player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat($"{spell.Name} spell not implemented, yet!", ChatMessageType.System)
                );
            }
            else
            {
                player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat($"Invalid spell id {SpellDID ?? 0}", ChatMessageType.System)
                );
            }

            return;
        }

        // should be 'You cast', instead of 'Item cast'
        // omitting the item caster here, so player is also used for enchantment registry caster,
        // which could prevent some scenarios with spamming enchantments from multiple food sources to protect against dispels
        player.TryCastSpell(spell, player, this, tryResist: false);
    }

    public void CastAddedSpell(Player player)
    {
        var spell = new Spell(Spell2.Value) { SpellDurationMod = GetSpellDurationMod(player) };

        if (spell.NotFound)
        {
            if (spell._spellBase != null)
            {
                player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat($"{spell.Name} spell not implemented, yet!", ChatMessageType.System)
                );
            }
            else
            {
                player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat($"Invalid added spell id {Spell2 ?? 0}", ChatMessageType.System)
                );
            }

            return;
        }

        player.TryCastSpell(spell, player, this, tryResist: false);
    }

    public Sound GetUseSound()
    {
        var useSound = UseSound;

        if (useSound == Sound.Invalid)
        {
            useSound = Sound.Eat1;
        }

        return useSound;
    }
}
