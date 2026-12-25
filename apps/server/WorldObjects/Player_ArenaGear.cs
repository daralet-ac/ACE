using System.Linq;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Factories;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.WorldObjects;

/// <summary>
/// What an arena match does to a fighter's gear and enchantments, so that they fight on even terms. The gear keeps its own
/// stats underneath (MatchStats), and gets them back when the fighter leaves the match or takes it off.
/// </summary>
partial class Player
{
    /// <summary>
    /// True from arriving in the arena until leaving the match: worn gear has the match's stats, and its spells are off
    /// </summary>
    public bool IsInArenaGear { get; private set; }

    /// <summary>
    /// Takes away every enchantment the fighter came with, their gear's spells among them, and gives the gear they wear the
    /// match's stats
    /// </summary>
    /// <param name="trinketSlots">How many Sigil Trinket slots the match uses</param>
    private void BeginArenaGear(int trinketSlots)
    {
        IsInArenaGear = true;
        SigilTrinketSlots = trinketSlots;

        // saved with the character, for RestoreArenaGearOnLogin
        SetProperty(PropertyBool.ArenaGear, true);

        RemoveEnchantmentsForArena();

        foreach (var item in EquippedObjects.Values.ToList())
        {
            // worked out from the item's own stats
            SetEquippedMatchStats(item, null);
            SetEquippedMatchStats(item, GetArenaStats(item));
        }

        UpdateAfterArenaGearChange();
    }

    /// <summary>
    /// Gives the gear a fighter wears its own stats and spells back
    /// </summary>
    private void EndArenaGear()
    {
        if (!IsInArenaGear)
        {
            return;
        }

        IsInArenaGear = false;
        SigilTrinketSlots = 3;

        foreach (var item in EquippedObjects.Values.ToList())
        {
            SetEquippedMatchStats(item, null);
        }

        UpdateAfterArenaGearChange();
        RestoreGearSpells();
    }

    /// <summary>
    /// Called on login, for a character saved in a match (the server went down during it): their gear's spells were off, and
    /// nothing else puts them back while it stays on
    /// </summary>
    private void RestoreArenaGearOnLogin()
    {
        if (GetProperty(PropertyBool.ArenaGear) == true)
        {
            UpdateAfterArenaGearChange();
            RestoreGearSpells();
        }
    }

    /// <summary>
    /// Gives an item put on during a match the match's stats. Called before it's counted among the worn gear.
    /// </summary>
    internal void ApplyArenaStats(WorldObject item)
    {
        if (IsInArenaGear)
        {
            item.SetMatchStats(null);
            item.SetMatchStats(GetArenaStats(item));
        }
    }

    private MatchStats GetArenaStats(WorldObject item)
    {
        return LootGenerationFactory.GetArenaStats(item, Level ?? 1);
    }

    /// <summary>
    /// Everything worked out from the stats of the gear they wear
    /// </summary>
    private void UpdateAfterArenaGearChange()
    {
        UpdateArmorModBuffs();
        SigilTrinket.UpdateReservedVitals(this);

        foreach (var item in EquippedObjects.Values.ToList())
        {
            UpdateGearRatingBuffs(item);

            if (item is SigilTrinket)
            {
                // the client times a trinket's cooldown from its own copy of it
                Session.Network.EnqueueSend(new GameMessageUpdateObject(item));
            }
        }

        HandleMaxHealthUpdate();
        HandleRunRateUpdate();
    }

    /// <summary>
    /// A trinket taken off in a match has its own cooldown again, which the client only learns from a new copy of it. Sent once
    /// it is in a pack, as the copy says where it is.
    /// </summary>
    private void SendTrinketOnceInPack(WorldObject trinket)
    {
        var chain = new ActionChain();
        chain.AddDelaySeconds(0.5);
        chain.AddAction(
            this,
            () =>
            {
                if (GetInventoryItem(trinket.Guid) != null)
                {
                    Session.Network.EnqueueSend(new GameMessageUpdateObject(trinket));
                }
            }
        );
        chain.EnqueueChain();
    }

    /// <summary>
    /// Takes away the fighter's enchantments and their gear's, good and bad. What isn't a buff stays: cooldowns, vitae, being
    /// Shrouded, what their combat focus gives, and what lasts through death.
    /// </summary>
    private void RemoveEnchantmentsForArena()
    {
        var trinket = GetEquippedTrinket();

        var toRemove = Biota
            .PropertiesEnchantmentRegistry.Clone(BiotaDatabaseLock)
            .Where(i => !StaysInArena(i, trinket))
            .ToList();

        EnchantmentManager.Dispel(toRemove);

        // spells cast on their weapons and armor, whether by them or by the item itself
        foreach (var item in GetAllPossessions())
        {
            if (item.EnchantmentManager.HasEnchantments)
            {
                item.EnchantmentManager.Dispel(
                    item.Biota.PropertiesEnchantmentRegistry.Clone(item.BiotaDatabaseLock).Where(i => i.SpellId <= short.MaxValue).ToList()
                );
            }
        }
    }

    private bool StaysInArena(PropertiesEnchantmentRegistry enchantment, WorldObject trinket)
    {
        // cooldowns
        if (enchantment.SpellId > short.MaxValue || EnchantmentManager.DeathPersistentSpellCategory(enchantment.SpellCategory))
        {
            return true;
        }

        if (
            (SpellId)enchantment.SpellId
            is SpellId.Vitae
                or SpellId.Shrouded
                or SpellId.CurseWeakness1
                or SpellId.CombatModeRunDebuff
                or SpellId.StealthRunDebuff
        )
        {
            return true;
        }

        // the gear's skill bonuses, which UpdateArmorModBuffs then sets to the match's
        if (GearModBuffSpellIds.Contains((uint)enchantment.SpellId))
        {
            return true;
        }

        return enchantment.Duration == -1 && enchantment.CasterObjectId == Guid.Full && IsCombatFocusSpell(enchantment, trinket);
    }

    /// <summary>
    /// Turns the spells of the gear they wear back on, as putting it on does. Someone defeated gets them once they are stood
    /// up again, as spells can't be cast on the dead.
    /// </summary>
    private void RestoreGearSpells()
    {
        if (IsInArenaGear || Session?.Player != this)
        {
            return;
        }

        if (IsDead || IsInDeathProcess)
        {
            var chain = new ActionChain();
            chain.AddDelaySeconds(1.0);
            chain.AddAction(this, RestoreGearSpells);
            chain.EnqueueChain();
            return;
        }

        foreach (var item in EquippedObjects.Values.ToList())
        {
            if (ActivatesSpellsWhenEquipped(item))
            {
                TryActivateSpells(item);
            }
        }

        foreach (var set in EquippedObjects.Values.Where(i => i.HasItemSet).GroupBy(i => i.EquipmentSetId).ToList())
        {
            var setItems = set.ToList();

            foreach (var spell in GetSpellSet(setItems))
            {
                CreateItemSpell(setItems.Last(), spell.Id);
            }
        }

        RemoveProperty(PropertyBool.ArenaGear);
    }

    /// <summary>
    /// The only things of their own a fighter can use in a match are healing kits, combat abilities and what they wield
    /// </summary>
    private bool CanUseInArena(WorldObject item)
    {
        return !IsInArenaGear
            || item is Healer or Book or ACE.Server.WorldObjects.Container
            || item.CombatAbilityId != null
            || item.CurrentWieldedLocation != null;
    }

    private void SendArenaUseRefusal(WorldObject item)
    {
        SendTransientError($"You can't use the {item.Name} in the arena. Only healing kits are allowed.");
        SendUseDoneEvent();
    }
}
