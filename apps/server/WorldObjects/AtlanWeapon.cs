using System.Collections.Generic;
using ACE.Database;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity.Actions;
using ACE.Server.Factories;
using ACE.Server.Managers;
using ACE.Server.Network.GameMessages.Messages;
using Serilog;

namespace ACE.Server.WorldObjects;

/// <summary>
/// Atlan weapons: quest weapons with a grade (PropertyInt.AtlanGrade) that take an elemental stone. The stone changes the
/// weapon in place, so its rolls stay with it, and stays with the player. The Stone Tool takes its effects back off.
/// </summary>
public static class AtlanWeapon
{
    private static readonly ILogger _log = Log.ForContext(typeof(AtlanWeapon));

    public const uint StoneToolWcid = 6127;

    /// <summary>
    /// Pyreal Ingot, which folds together with another one
    /// </summary>
    public const uint PyrealIngotWcid = 6330;

    /// <summary>
    /// What a stone gives a weapon. Look is the property that names the weenie the weapon borrows its looks from.
    /// </summary>
    public sealed record Stone(string Name, DamageType Element, SpellId Bolt, PropertyDataId Look);

    public static readonly IReadOnlyDictionary<uint, Stone> MinorStones = new Dictionary<uint, Stone>
    {
        { 6318, new Stone("Sparking", DamageType.Electric, SpellId.LightningBolt5, PropertyDataId.AtlanLookSparking) },
        { 6319, new Stone("Stinging", DamageType.Acid, SpellId.AcidStream5, PropertyDataId.AtlanLookStinging) },
        { 6320, new Stone("Smoldering", DamageType.Fire, SpellId.FlameBolt5, PropertyDataId.AtlanLookSmoldering) },
        { 6321, new Stone("Shivering", DamageType.Cold, SpellId.FrostBolt5, PropertyDataId.AtlanLookShivering) },
    };

    private static readonly SpellId[] WeaponCantrips =
    [
        SpellId.CANTRIPBLOODTHIRST1,
        SpellId.CANTRIPHEARTTHIRST1,
        SpellId.CANTRIPDEFENDER1,
        SpellId.CANTRIPSWIFTHUNTER1,
    ];

    private static readonly SpellId[] CasterCantrips =
    [
        SpellId.CantripSpiritThirst1,
        SpellId.CantripHermeticLink1,
        SpellId.CANTRIPDEFENDER1,
    ];

    private static readonly PropertyDataId[] LookDataIds =
    [
        PropertyDataId.Setup,
        PropertyDataId.PaletteBase,
        PropertyDataId.ClothingBase,
        PropertyDataId.Icon,
    ];

    private static readonly PropertyInt[] LookInts = [PropertyInt.PaletteTemplate, PropertyInt.UiEffects];

    public static AtlanGrade GetGrade(WorldObject wo)
    {
        return (AtlanGrade)(wo.GetProperty(PropertyInt.AtlanGrade) ?? 0);
    }

    public static bool IsAtlanWeapon(WorldObject wo)
    {
        return GetGrade(wo) != AtlanGrade.None;
    }

    public static bool HasStone(WorldObject wo)
    {
        return wo.GetProperty(PropertyInt.AtlanStone) != null;
    }

    /// <summary>
    /// Whether this is an Atlan weapon without mana, which loses its bolt, cleaving and special property. Like any
    /// item's spells, they come back when it is wielded again after a refill: until then it isn't affecting its wielder,
    /// and ManaConsumersTick wouldn't burn its mana.
    /// </summary>
    public static bool IsOutOfMana(WorldObject wo)
    {
        if (wo == null || !IsAtlanWeapon(wo))
        {
            return false;
        }

        return (wo.ItemCurMana ?? 0) <= 0 || (wo.CurrentWieldedLocation != null && !wo.IsAffecting);
    }

    public static bool IsStoneOrTool(WorldObject wo)
    {
        return wo.WeenieClassId == StoneToolWcid || MinorStones.ContainsKey(wo.WeenieClassId);
    }

    public static void UseObjectOnTarget(Player player, WorldObject source, WorldObject target)
    {
        if (player.IsBusy)
        {
            player.SendUseDoneEvent(WeenieError.YoureTooBusy);
            return;
        }

        if (!RecipeManager.VerifyUse(player, source, target, true))
        {
            player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
            return;
        }

        if (GetRefusal(source, target) is { } refusal)
        {
            player.Session.Network.EnqueueSend(new GameMessageSystemChat(refusal, ChatMessageType.Craft));
            player.SendUseDoneEvent();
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

        actionChain.AddAction(
            player,
            () =>
            {
                // either may have been moved or changed during the animation
                if (!RecipeManager.VerifyUse(player, source, target, true) || GetRefusal(source, target) != null)
                {
                    player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
                    return;
                }

                var oldName = target.Name;

                if (MinorStones.TryGetValue(source.WeenieClassId, out var stone))
                {
                    ApplyStone(target, source.WeenieClassId, stone);
                }
                else
                {
                    RemoveStone(target, DatabaseManager.World.GetCachedWeenie(target.WeenieClassId));
                }

                player.EnqueueBroadcast(new GameMessageUpdateObject(target));

                // the client moves an updated item to the front of its pack
                player.MoveItemToFirstContainerSlot(target);

                player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        stone != null
                            ? $"The {source.Name} lends its power to the {oldName}. It is now a {target.Name}."
                            : $"You draw the stone's power out of the {oldName}.",
                        ChatMessageType.Craft
                    )
                );
                player.SendUseDoneEvent();
            }
        );

        player.EnqueueMotion(actionChain, MotionCommand.Ready);

        actionChain.AddAction(player, () => player.IsBusy = false);
        actionChain.EnqueueChain();

        player.NextUseTime = System.DateTime.UtcNow.AddSeconds(animTime);
    }

    /// <summary>
    /// Why this stone or tool can't be used on this Atlan weapon now, or null if it can
    /// </summary>
    internal static string GetRefusal(WorldObject source, WorldObject target)
    {
        if (source.WeenieClassId == StoneToolWcid)
        {
            return HasStone(target) ? null : $"The {target.Name} has no stone's power to remove.";
        }

        return HasStone(target)
            ? $"The {target.Name} already holds a stone's power. Use a Stone Tool on it first."
            : null;
    }

    /// <summary>
    /// Gives the weapon a stone's element, cleaving, bolt, cantrips and look, and brings out the bolt chance and
    /// spellcraft it rolled at the forge
    /// </summary>
    internal static void ApplyStone(WorldObject weapon, uint stoneWcid, Stone stone)
    {
        if (weapon.MutableQuestItem)
        {
            LootGenerationFactory.MutateQuestItem(weapon);
        }

        weapon.SetProperty(PropertyInt.AtlanStone, (int)stoneWcid);

        weapon.W_DamageType = stone.Element;
        weapon.ResistanceModifierType = stone.Element;
        weapon.ResistanceModifier = AtlanGrades.GetElementalCleaving(GetGrade(weapon));

        weapon.ProcSpell = (uint)stone.Bolt;
        weapon.ProcSpellRate = weapon.GetProperty(PropertyFloat.AtlanBoltChance);
        weapon.ProcSpellSelfTargeted = false;
        weapon.ItemSpellcraft = weapon.GetProperty(PropertyInt.AtlanSpellcraft);

        foreach (var cantrip in GetCantrips(weapon))
        {
            weapon.Biota.GetOrAddKnownSpell((int)cantrip, weapon.BiotaDatabaseLock, out _);
        }

        var lookWcid = weapon.GetProperty(stone.Look);
        var look = lookWcid != null ? DatabaseManager.World.GetCachedWeenie(lookWcid.Value) : null;

        if (look == null)
        {
            _log.Warning("ApplyStone() - {Name} ({Wcid}) has no {Look} weenie.", weapon.Name, weapon.WeenieClassId, stone.Look);
        }

        CopyLook(weapon, look);
        weapon.Name = GetStoneName(weapon.Name, stone.Name);
    }

    /// <summary>
    /// Takes everything a stone gave the weapon back off. What the weapon rolled stays. authored is the weapon's weenie,
    /// which has its plain name, look and damage type.
    /// </summary>
    internal static void RemoveStone(WorldObject weapon, Weenie authored)
    {
        weapon.RemoveProperty(PropertyInt.AtlanStone);

        weapon.W_DamageType = (DamageType)(authored?.GetProperty(PropertyInt.DamageType) ?? 0);
        weapon.ResistanceModifierType = null;
        weapon.ResistanceModifier = null;

        weapon.ProcSpell = null;
        weapon.ProcSpellRate = null;
        weapon.RemoveProperty(PropertyBool.ProcSpellSelfTargeted);
        weapon.ItemSpellcraft = null;

        foreach (var cantrip in GetCantrips(weapon))
        {
            weapon.Biota.TryRemoveKnownSpell((int)cantrip, weapon.BiotaDatabaseLock);
        }

        CopyLook(weapon, authored);

        if (authored?.GetProperty(PropertyString.Name) is { } name)
        {
            weapon.Name = name;
        }
    }

    /// <summary>
    /// Gives a thrown weapon's flying copy the look of the one in the hand
    /// </summary>
    internal static void CopyLookToProjectile(WorldObject weapon, WorldObject projectile)
    {
        if (!HasStone(weapon))
        {
            return;
        }

        foreach (var property in LookDataIds)
        {
            SetOrRemove(projectile, property, weapon.GetProperty(property));
        }

        foreach (var property in LookInts)
        {
            SetOrRemove(projectile, property, weapon.GetProperty(property));
        }
    }

    private static SpellId[] GetCantrips(WorldObject weapon)
    {
        return weapon.WeenieType == WeenieType.Caster ? CasterCantrips : WeaponCantrips;
    }

    /// <summary>
    /// "Fine Atlan Sword" with a Shivering stone is a "Fine Shivering Atlan Sword"
    /// </summary>
    internal static string GetStoneName(string name, string stone)
    {
        var index = name.IndexOf("Atlan", System.StringComparison.Ordinal);

        return index < 0 ? $"{stone} {name}" : name.Insert(index, stone + " ");
    }

    private static void CopyLook(WorldObject weapon, Weenie look)
    {
        if (look == null)
        {
            return;
        }

        foreach (var property in LookDataIds)
        {
            SetOrRemove(weapon, property, look.GetProperty(property));
        }

        foreach (var property in LookInts)
        {
            SetOrRemove(weapon, property, look.GetProperty(property));
        }
    }

    private static void SetOrRemove(WorldObject wo, PropertyDataId property, uint? value)
    {
        if (value != null)
        {
            wo.SetProperty(property, value.Value);
        }
        else
        {
            wo.RemoveProperty(property);
        }
    }

    private static void SetOrRemove(WorldObject wo, PropertyInt property, int? value)
    {
        if (value != null)
        {
            wo.SetProperty(property, value.Value);
        }
        else
        {
            wo.RemoveProperty(property);
        }
    }

    /// <summary>
    /// Brings a player's item made before a change up to date: an Atlan weapon's rolls, and a Pyreal Ingot from before
    /// ingots could be used on each other. Returns true if it changed.
    /// </summary>
    internal static bool BringUpToDate(WorldObject wo)
    {
        if (wo.WeenieClassId == PyrealIngotWcid)
        {
            return RefreshIngot(wo, DatabaseManager.World.GetCachedWeenie(PyrealIngotWcid));
        }

        return LootGenerationFactory.UpgradeAtlanWeaponRolls(wo);
    }

    internal static bool RefreshIngot(WorldObject ingot, Weenie authored)
    {
        if (authored?.GetProperty(PropertyInt.TargetType) is not { } targetType || ingot.GetProperty(PropertyInt.TargetType) == targetType)
        {
            return false;
        }

        ingot.SetProperty(PropertyInt.TargetType, targetType);

        if (authored.GetProperty(PropertyInt.ItemUseable) is { } useable)
        {
            ingot.SetProperty(PropertyInt.ItemUseable, useable);
        }

        foreach (var text in new[] { PropertyString.Use, PropertyString.LongDesc })
        {
            if (authored.GetProperty(text) is { } value)
            {
                ingot.SetProperty(text, value);
            }
        }

        return true;
    }
}
