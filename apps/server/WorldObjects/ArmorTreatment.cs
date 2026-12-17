using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Common;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Managers;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.WorldObjects;

/// <summary>
/// The armor treatments, set by PropertyInt.ArmorTreatmentKind on the treatment item.
/// </summary>
public enum ArmorTreatmentKind
{
    /// <summary>
    /// Armorsmithing, made from Chitin: slashing, piercing and bludgeoning
    /// </summary>
    TemperingCompound = 1,

    /// <summary>
    /// Leatherworking, made from leather: acid and cold
    /// </summary>
    HideDubbin = 2,

    /// <summary>
    /// Weaving, made from fur: fire and lightning
    /// </summary>
    FurLining = 3,
}

/// <summary>
/// Armor treatments. A piece of armor holds one at a time, for an hour. While it lasts, the piece's protection
/// against the treatment's damage types rises by a share of its own ArmorModVs value (server property
/// armor_treatment_bonus). Using another kind asks first, then replaces it; using the same kind starts its hour again.
/// Used on yourself, a treatment covers every worn piece it can, one item per piece.
/// </summary>
public class ArmorTreatment : Stackable
{
    /// <summary>
    /// A new biota be created taking all of its values from weenie.
    /// </summary>
    public ArmorTreatment(Weenie weenie, ObjectGuid guid)
        : base(weenie, guid)
    {
        SetEphemeralValues();
    }

    /// <summary>
    /// Restore a WorldObject from the database.
    /// </summary>
    public ArmorTreatment(Biota biota)
        : base(biota)
    {
        SetEphemeralValues();
    }

    private void SetEphemeralValues() { }

    /// <summary>
    /// How long a treatment lasts, in seconds
    /// </summary>
    public const double DurationSeconds = 3600;

    public static ArmorTreatmentKind? GetKind(WorldObject obj)
    {
        var kind = obj?.GetProperty(PropertyInt.ArmorTreatmentKind);

        return kind is >= (int)ArmorTreatmentKind.TemperingCompound and <= (int)ArmorTreatmentKind.FurLining
            ? (ArmorTreatmentKind)kind.Value
            : null;
    }

    /// <summary>
    /// The damage types a treatment protects against
    /// </summary>
    public static DamageType GetDamageTypes(ArmorTreatmentKind kind)
    {
        return kind switch
        {
            ArmorTreatmentKind.TemperingCompound => DamageType.Slash | DamageType.Pierce | DamageType.Bludgeon,
            ArmorTreatmentKind.HideDubbin => DamageType.Acid | DamageType.Cold,
            _ => DamageType.Fire | DamageType.Electric,
        };
    }

    public static string GetName(ArmorTreatmentKind kind)
    {
        return kind switch
        {
            ArmorTreatmentKind.TemperingCompound => "Tempering Compound",
            ArmorTreatmentKind.HideDubbin => "Hide Dubbin",
            _ => "Fur Lining",
        };
    }

    public static string GetDamageTypesText(ArmorTreatmentKind kind)
    {
        return kind switch
        {
            ArmorTreatmentKind.TemperingCompound => "slashing, piercing and bludgeoning",
            ArmorTreatmentKind.HideDubbin => "acid and cold",
            _ => "fire and lightning",
        };
    }

    /// <summary>
    /// The share of a piece's own protection a treatment adds (0.10 = 10%)
    /// </summary>
    public static double BonusPercent => PropertyManager.GetDouble("armor_treatment_bonus").Item;

    private static string PercentText => $"{Math.Round(BonusPercent * 100)}%";

    /// <summary>
    /// Armor that can take a treatment: anything with an armor level except shields, whose protection isn't read per damage type
    /// </summary>
    public static bool IsTreatable(WorldObject target)
    {
        return target != null && (target.ArmorLevel ?? 0) > 0 && !target.IsShield && target is not Creature;
    }

    /// <summary>
    /// The treatment still on this armor, if any, and how long it has left
    /// </summary>
    public static (ArmorTreatmentKind? Kind, double SecondsLeft) GetActiveTreatment(WorldObject armor, double? now = null)
    {
        var kind = GetKind(armor);
        var expiration = armor?.GetProperty(PropertyFloat.ArmorTreatmentExpiration);

        if (kind == null || expiration == null)
        {
            return (null, 0);
        }

        var secondsLeft = expiration.Value - (now ?? Time.GetUnixTime());

        return secondsLeft > 0 ? (kind, secondsLeft) : (null, 0);
    }

    /// <summary>
    /// What the treatment adds to this piece's resistance against the damage type, on top of its own ArmorModVs value
    /// </summary>
    /// <param name="baseResistance">The piece's ArmorModVs value for the damage type</param>
    public static double GetResistanceBonus(WorldObject armor, DamageType damageType, double baseResistance)
    {
        // the server property is only read when a treatment applies, so untreated armor costs nothing per hit
        return baseResistance > 0 && Covers(armor, damageType) ? baseResistance * BonusPercent : 0;
    }

    /// <summary>
    /// What the treatment adds to this piece's resistance, for a given bonus share
    /// </summary>
    public static double GetResistanceBonus(WorldObject armor, DamageType damageType, double baseResistance, double bonusPercent, double? now = null)
    {
        return baseResistance > 0 && Covers(armor, damageType, now) ? baseResistance * bonusPercent : 0;
    }

    /// <summary>
    /// True while a treatment on this armor protects against the damage type
    /// </summary>
    public static bool Covers(WorldObject armor, DamageType damageType, double? now = null)
    {
        var (kind, _) = GetActiveTreatment(armor, now);

        return kind != null && (GetDamageTypes(kind.Value) & damageType) != 0;
    }

    /// <summary>
    /// Why the treatment can't go on this item, or null if it can
    /// </summary>
    public static string GetTargetError(ArmorTreatmentKind kind, WorldObject source, WorldObject target)
    {
        if (!IsTreatable(target))
        {
            return $"{GetName(kind)} can only be used on armor, or on yourself to treat the armor you wear.";
        }

        var maxWieldReq = ArmorPatch.GetMaxWieldReq(source);

        if (maxWieldReq.HasValue && !ArmorPatch.CanPatch(ArmorPatch.GetTargetWieldReq(target), maxWieldReq.Value))
        {
            return $"The {target.NameWithMaterial} is too fine for {source.Name}. It can only be used on armor with a wield requirement of {maxWieldReq.Value} or less.";
        }

        return null;
    }

    /// <summary>
    /// The question to ask before treating one piece, or null if nothing would be replaced
    /// </summary>
    public static string GetConfirmQuestion(ArmorTreatmentKind kind, WorldObject source, WorldObject target, double now)
    {
        var (active, secondsLeft) = GetActiveTreatment(target, now);

        if (active == null)
        {
            return null;
        }

        if (active == kind)
        {
            return $"The {target.NameWithMaterial} is still treated for {FormatTime(secondsLeft)}. Using the {source.Name} starts its hour again.";
        }

        return $"The {target.NameWithMaterial} has {GetName(active.Value)} for {FormatTime(secondsLeft)} more. The {source.Name} replaces it.";
    }

    /// <summary>
    /// The worn pieces a treatment used on yourself would cover: armor that fits under the item's wield cap
    /// and doesn't carry a different treatment
    /// </summary>
    public static List<WorldObject> GetWornTargets(ArmorTreatmentKind kind, WorldObject source, IEnumerable<WorldObject> worn, double now)
    {
        return worn.Where(item =>
                GetTargetError(kind, source, item) == null
                && GetActiveTreatment(item, now).Kind is var active
                && (active == null || active == kind)
            )
            .OrderBy(item => item.Guid.Full)
            .ToList();
    }

    public override void HandleActionUseOnTarget(Player player, WorldObject target)
    {
        UseObjectOnTarget(player, this, target);
    }

    private static void SendCraftMessage(Player player, string message)
    {
        player.Session.Network.EnqueueSend(new GameMessageSystemChat(message, ChatMessageType.Craft));
        player.SendUseDoneEvent();
    }

    public static void UseObjectOnTarget(Player player, WorldObject source, WorldObject target, bool confirmed = false)
    {
        if (player.IsBusy)
        {
            player.SendUseDoneEvent(WeenieError.YoureTooBusy);
            return;
        }

        var kind = GetKind(source);

        if (kind == null || player.FindObject(source.Guid.Full, Player.SearchLocations.MyInventory) == null)
        {
            player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
            return;
        }

        var now = Time.GetUnixTime();
        List<WorldObject> targets;

        if (target == player)
        {
            var allWorn = GetWornTargets(kind.Value, source, player.EquippedObjects.Values, now);

            if (allWorn.Count == 0)
            {
                SendCraftMessage(
                    player,
                    $"None of the armor you wear can take {GetName(kind.Value)}: it needs armor with a wield requirement of {ArmorPatch.GetMaxWieldReq(source) ?? 0} or less, without a different treatment."
                );
                return;
            }

            var stackSize = source.StackSize ?? 1;
            targets = allWorn.Take(stackSize).ToList();

            if (!confirmed)
            {
                var count = targets.Count == 1 ? "1 worn piece" : $"{targets.Count} worn pieces";
                var used = targets.Count == 1 ? $"1 {source.Name}" : $"{targets.Count} {source.PluralName ?? source.Name + "s"}";
                var shortText = targets.Count < allWorn.Count ? $" You have enough for {targets.Count} of the {allWorn.Count} pieces that can take it." : "";

                Ask(player, source, target, $"Treat {count} with {GetName(kind.Value)}, using {used}?{shortText}");
                return;
            }
        }
        else
        {
            // worn armor can be treated too: its protection is read from it on every hit
            if (!RecipeManager.VerifyUse(player, source, target))
            {
                player.SendUseDoneEvent(WeenieError.YouDoNotPassCraftingRequirements);
                return;
            }

            var targetError = GetTargetError(kind.Value, source, target);

            if (targetError != null)
            {
                SendCraftMessage(player, targetError);
                return;
            }

            var question = GetConfirmQuestion(kind.Value, source, target, now);

            if (!confirmed && question != null)
            {
                Ask(player, source, target, question);
                return;
            }

            targets = [target];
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
                var applyTime = Time.GetUnixTime();

                foreach (var piece in targets)
                {
                    Apply(piece, kind.Value, applyTime);
                    player.EnqueueBroadcast(new GameMessageUpdateObject(piece));
                }

                player.TryConsumeFromInventoryWithNetworking(source, targets.Count);

                var what = targets.Count == 1 ? $"the {targets[0].NameWithMaterial}" : $"{targets.Count} pieces of your armor";

                player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"You treat {what} with {GetName(kind.Value)}. {GetEffectText(kind.Value)} for the next hour.",
                        ChatMessageType.Craft
                    )
                );
            }
        );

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

    private static void Ask(Player player, WorldObject source, WorldObject target, string question)
    {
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
    }

    /// <summary>
    /// Puts the treatment on the armor for an hour, replacing any other
    /// </summary>
    public static void Apply(WorldObject target, ArmorTreatmentKind kind, double now)
    {
        target.SetProperty(PropertyInt.ArmorTreatmentKind, (int)kind);
        target.SetProperty(PropertyFloat.ArmorTreatmentExpiration, now + DurationSeconds);
    }

    public static string GetEffectText(ArmorTreatmentKind kind)
    {
        return $"Its protection against {GetDamageTypesText(kind)} rises {PercentText}";
    }

    public static string FormatTime(double seconds)
    {
        return WeaponTreatment.FormatTime(seconds);
    }

    /// <summary>
    /// The treatment's entry for the appraisal's Additional Properties list and its Property Descriptions line,
    /// or null when the armor has no treatment
    /// </summary>
    public static (string Name, string Description)? GetAppraisalProperty(WorldObject armor, double? bonusPercent = null, double? now = null)
    {
        var (active, secondsLeft) = GetActiveTreatment(armor, now);

        if (active == null)
        {
            return null;
        }

        var name = GetName(active.Value);
        var percent = $"{Math.Round((bonusPercent ?? BonusPercent) * 100)}%";

        return (
            name,
            $"~ {name}: Raises this piece's protection against {GetDamageTypesText(active.Value)} by {percent} of its own value. "
                + $"Wears off in {FormatTime(secondsLeft)}.\n"
        );
    }
}
