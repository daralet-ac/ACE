using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Common;
using ACE.Entity.Enum;
using ACE.Server.Arena;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Factories.Tables;
using ACE.Server.Network.GameMessages.Messages;

namespace ACE.Server.WorldObjects;

/// <summary>
/// Sigil Trinket effects that are triggered and applied in one place. Each one makes sure it would do something before it
/// tries to trigger, since a trigger spends one of the trinket's uses and starts its cooldown.
/// </summary>
partial class Player
{
    private const int BastionBlocks = 2;
    private const double BastionDuration = 10.0;
    private const double ShadowsDuration = 5.0;
    private const double TrinketBuffDuration = 10.0;
    private const double GuidanceDuration = 15.0;
    private const float FellowBuffRange = 30.0f;
    private const float ScrutinyRange = 10.0f;
    private const int ScrutinyTargets = 2;

    /// <summary>
    /// The stamina the last melee or missile attack cost
    /// </summary>
    private int LastAttackStaminaCost;

    private bool _pursuitReady;
    private int _bastionBlocksLeft;
    private double _bastionExpires;
    private double _shadowsExpires;

    /// <summary>
    /// Nothing can detect this player for a few seconds, after vanishing or from the Sigil Goggles of Shadows
    /// </summary>
    private bool CannotBeDetected =>
        Time.GetUnixTime() < LastVanishActivated + 5 || Time.GetUnixTime() < _shadowsExpires;

    /// <summary>
    /// Rolls the trigger of an equipped trinket with this effect. Returns the trinket that triggered, or null.
    /// </summary>
    private SigilTrinket TryTriggerSigilTrinket(Skill skill, Enum effectId)
    {
        var equippedSigilTrinkets = GetEquippedSigilTrinkets();
        if (equippedSigilTrinkets.Count == 0)
        {
            return null;
        }

        var sigilTrinketEvent = new SigilTrinketEvent
        {
            Player = this,
            Skill = skill,
            EffectId = effectId
        };

        return equippedSigilTrinkets.FirstOrDefault(sigilTrinketEvent.HasReadySigilTrinketEffect);
    }

    private void SendSigilTrinketMessage(string message, ChatMessageType type = ChatMessageType.CombatSelf)
    {
        Session.Network.EnqueueSend(new GameMessageSystemChat(message, type));
    }

    /// <summary>
    /// Puts a buff on this player that lasts this many seconds, longer with Lingering. Its level is the tier of the trinket
    /// wearer's weapon. In a category of its own, it adds to the same kind of buff from elsewhere.
    /// </summary>
    private void ApplySigilTrinketBuff(
        SpellId level1SpellId,
        int level,
        double seconds,
        bool isLingering,
        float strength = 1.0f,
        SpellCategory? category = null
    )
    {
        var spellId = SpellLevelProgression.GetSpellAtLevel(level1SpellId, level, true);
        var spell = new Spell(spellId);

        if (spell.NotFound)
        {
            _log.Error("ApplySigilTrinketBuff({Player}) - spell {SpellId} not found", Name, spellId);
            return;
        }

        spell.SpellStatModVal = strength;
        spell.SpellDurationMod =
            SigilTrinketEvent.DurationModFor(spell.Duration, seconds)
            * (isLingering ? TrinketTinkering.LingeringDurationMod : 1.0f);
        spell.CategoryOverride = category;

        CreateEnchantment(this, this, this, spell, showMsg: false);
        DoSpellEffects(spell, this, this);
    }

    private int GetSigilTrinketBuffLevel()
    {
        return DamageFormulas.GetWeaponMasterTier(GetEquippedWeapon()?.Tier);
    }

    private static bool IsLingering(SigilTrinket sigilTrinket)
    {
        return TrinketTinkering.HasImbue(sigilTrinket, SigilTrinketImbue.Lingering);
    }

    /// <summary>
    /// Puts a buff on this player and every fellow nearby. Each fellow gets it in their own tick.
    /// Returns how many fellows it reaches.
    /// </summary>
    private int ApplySigilTrinketFellowshipBuff(
        SigilTrinket sigilTrinket,
        SpellId level1SpellId,
        double seconds,
        string fellowMessage,
        SpellCategory? category = null
    )
    {
        var level = GetSigilTrinketBuffLevel();
        var isLingering = IsLingering(sigilTrinket);

        ApplySigilTrinketBuff(level1SpellId, level, seconds, isLingering, category: category);

        if (Fellowship == null)
        {
            return 0;
        }

        var reached = 0;

        foreach (var fellow in Fellowship.GetFellowshipMembers().Values)
        {
            if (
                fellow == this
                || fellow.IsDead
                || !PhysicsObj.ObjMaint.VisibleObjectsContainsKey(fellow.Guid.Full)
                || GetDistance(fellow) > FellowBuffRange
                || ArenaManager.CheckPlayerVsPlayer(this, fellow, harmful: false) == ArenaVerdict.Refused
            )
            {
                continue;
            }

            reached++;

            fellow.EnqueueAction(
                new ActionEventDelegate(() =>
                {
                    if (fellow.IsDead || fellow.IsLoggingOut)
                    {
                        return;
                    }

                    fellow.ApplySigilTrinketBuff(level1SpellId, level, seconds, isLingering, category: category);
                    fellow.SendSigilTrinketMessage(fellowMessage, ChatMessageType.Magic);
                })
            );
        }

        return reached;
    }

    private static string DescribeFellows(int count)
    {
        return count switch
        {
            0 => "you",
            1 => "you and 1 fellow",
            _ => $"you and {count} fellows"
        };
    }

    // --- DEFENDING ---

    /// <summary>
    /// Sigil Pocket Watch of Grit and of Reflexes, and Sigil Compass of Rallying and of Bastion.
    /// Called once an attack on this player has been evaded, blocked, parried or none of them.
    /// </summary>
    public void CheckForSigilTrinketsOnDefense(DamageEvent damageEvent)
    {
        CheckForGrit();

        if (damageEvent.Blocked)
        {
            CheckForRallying(Skill.Shield, "block");
            CheckForBastion(damageEvent);
        }
        else if (damageEvent.Parried)
        {
            if (damageEvent.DefenderWeapon is { IsTwoHanded: true })
            {
                CheckForRallying(Skill.TwoHandedCombat, "parry");
            }
        }
        else if (damageEvent.Evaded)
        {
            CheckForReflexes(damageEvent);
        }
    }

    private void CheckForGrit()
    {
        if (
            Stamina.Current >= Stamina.MaxValue
            || TryTriggerSigilTrinket(Skill.PhysicalDefense, SigilTrinketPhysicalDefenseEffect.Grit) == null
        )
        {
            return;
        }

        var restored = UpdateVitalDelta(Stamina, (int)(Stamina.MaxValue * SigilTrinketEvent.GritStaminaShare));

        SendSigilTrinketMessage($"Sigil Pocket Watch of Grit restores {restored} stamina!");
    }

    private void CheckForReflexes(DamageEvent damageEvent)
    {
        if (damageEvent.DefenderWeapon is null or { ItemType: ItemType.Caster })
        {
            return;
        }

        var sigilTrinket = TryTriggerSigilTrinket(Skill.PhysicalDefense, SigilTrinketPhysicalDefenseEffect.Reflexes);
        if (sigilTrinket == null)
        {
            return;
        }

        ApplySigilTrinketBuff(
            SpellId.SwiftKillerSelf1,
            GetSigilTrinketBuffLevel(),
            TrinketBuffDuration,
            IsLingering(sigilTrinket),
            SigilTrinketEvent.SwiftKillerStrength,
            SpellCategory.SigilTrinketReflexes
        );

        SendSigilTrinketMessage("Sigil Pocket Watch of Reflexes boosts your attack speed!");
    }

    private void CheckForRallying(Skill skill, string defense)
    {
        var sigilTrinket = TryTriggerSigilTrinket(skill, SigilTrinketShieldTwohandedCombatEffect.Rallying);
        if (sigilTrinket == null)
        {
            return;
        }

        var fellows = ApplySigilTrinketFellowshipBuff(
            sigilTrinket,
            SpellId.SigilTrinketShield1,
            TrinketBuffDuration,
            $"{Name}'s {defense} rallies you! Sigil Compass of Rallying shields you."
        );

        SendSigilTrinketMessage($"Sigil Compass of Rallying shields {DescribeFellows(fellows)}!");
    }

    /// <summary>
    /// Bastion's own blocks can't trigger it again: with its cooldown tinkered low, it would block everything
    /// </summary>
    private void CheckForBastion(DamageEvent damageEvent)
    {
        if (
            damageEvent.BlockedByTrinket
            || TryTriggerSigilTrinket(Skill.Shield, SigilTrinketShieldEffect.Bastion) == null
        )
        {
            return;
        }

        _bastionBlocksLeft = BastionBlocks;
        _bastionExpires = Time.GetUnixTime() + BastionDuration;

        SendSigilTrinketMessage($"Sigil Compass of Bastion readies you to block the next {BastionBlocks} attacks!");
    }

    /// <summary>
    /// Sigil Compass of Bastion: uses up one of the blocks it readied, if there's one left
    /// </summary>
    public bool TryUseBastionBlock()
    {
        if (_bastionBlocksLeft <= 0 || Time.GetUnixTime() > _bastionExpires)
        {
            return false;
        }

        _bastionBlocksLeft--;
        return true;
    }

    /// <summary>
    /// Sigil Pocket Watch of Bracing: the damage multiplier for an attack that's about to damage this player
    /// </summary>
    public float GetBracingDamageMod(float damage)
    {
        if (
            !SigilTrinketEvent.IsBracingHit(damage, Health.MaxValue)
            || TryTriggerSigilTrinket(Skill.PhysicalDefense, SigilTrinketPhysicalDefenseEffect.Bracing) == null
        )
        {
            return 1.0f;
        }

        SendSigilTrinketMessage(
            $"Sigil Pocket Watch of Bracing prevents {Math.Round(damage * (1.0f - SigilTrinketEvent.BracingDamageMod))} damage!"
        );

        return SigilTrinketEvent.BracingDamageMod;
    }

    /// <summary>
    /// Sigil Top of Attunement and Sigil Goggles of Misdirection. Called when a weapon or spell damages this player.
    /// </summary>
    public void CheckForSigilTrinketsOnDamaged(Creature attacker, DamageType damageType)
    {
        CheckForAttunement(damageType);
        CheckForMisdirection(attacker);
    }

    private void CheckForAttunement(DamageType damageType)
    {
        if (SigilTrinketEvent.GetElementalProtection(damageType) is not var (protection, element))
        {
            return;
        }

        var sigilTrinket = TryTriggerSigilTrinket(Skill.MagicDefense, SigilTrinketMagicDefenseEffect.Attunement);
        if (sigilTrinket == null)
        {
            return;
        }

        ApplySigilTrinketBuff(
            protection,
            GetSigilTrinketBuffLevel(),
            TrinketBuffDuration,
            IsLingering(sigilTrinket),
            category: SpellCategory.SigilTrinketAttunement
        );

        SendSigilTrinketMessage($"Sigil Top of Attunement protects you from {element}!", ChatMessageType.Magic);
    }

    private void CheckForMisdirection(Creature attacker)
    {
        if (
            attacker == null
            || !attacker.CanLoseThreatTowards(this)
            || TryTriggerSigilTrinket(Skill.Deception, SigilTrinketDeceptionEffect.Misdirection) == null
        )
        {
            return;
        }

        attacker.HalveThreatTowards(this);

        SendSigilTrinketMessage($"Sigil Goggles of Misdirection halves {attacker.Name}'s threat towards you!");
    }

    /// <summary>
    /// Sigil Top of Negation: returns true if it cancels this enchantment, which an enemy is about to put on the player or
    /// on an item they're wielding
    /// </summary>
    public bool TryNegateEnchantment(WorldObject caster, Spell spell)
    {
        if (
            !spell.IsHarmful
            || !spell.IsResistable
            || caster is not Creature
            || caster == this
            || TryTriggerSigilTrinket(Skill.MagicDefense, SigilTrinketMagicDefenseEffect.Negation) == null
        )
        {
            return false;
        }

        SendSigilTrinketMessage($"Sigil Top of Negation cancels {caster.Name}'s {spell.Name}!", ChatMessageType.Magic);

        return true;
    }

    /// <summary>
    /// Sigil Top of Retribution. Called when this player fully resists a spell.
    /// </summary>
    public void CheckForRetribution(WorldObject caster, Spell spell)
    {
        if (!spell.IsHarmful || caster is not Creature || caster == this)
        {
            return;
        }

        var sigilTrinket = TryTriggerSigilTrinket(Skill.MagicDefense, SigilTrinketMagicDefenseEffect.Retribution);
        if (sigilTrinket == null)
        {
            return;
        }

        ApplySigilTrinketBuff(
            SpellId.SigilTrinketDamageBoost,
            GetSigilTrinketBuffLevel(),
            TrinketBuffDuration,
            IsLingering(sigilTrinket)
        );

        SendSigilTrinketMessage("Sigil Top of Retribution boosts your damage!", ChatMessageType.Magic);
    }

    /// <summary>
    /// Sigil Goggles of Shadows: returns true if this player stays hidden from a creature that was about to detect them
    /// </summary>
    private bool TryStayHiddenWithShadows()
    {
        if (TryTriggerSigilTrinket(Skill.Deception, SigilTrinketDeceptionEffect.Shadows) == null)
        {
            return false;
        }

        _shadowsExpires = Time.GetUnixTime() + ShadowsDuration;

        SendSigilTrinketMessage(
            $"Sigil Goggles of Shadows keeps you hidden! Nothing can detect you for {ShadowsDuration} seconds.",
            ChatMessageType.Broadcast
        );

        return true;
    }

    // --- ATTACKING ---

    /// <summary>
    /// The skill a puzzle box shared by Dual Wield and Missile triggers with for this attack, or null if it can't
    /// </summary>
    private Skill? GetPuzzleBoxSkill(DamageEvent damageEvent)
    {
        var isMissile = damageEvent.Weapon is { IsAmmoLauncher: true };

        foreach (var skill in new[] { Skill.Bow, Skill.DualWield })
        {
            if (SigilTrinketEvent.IsAttackWithSkill(skill, false, false, isMissile, IsDualWieldAttack))
            {
                return skill;
            }
        }

        return null;
    }

    /// <summary>
    /// Sigil Puzzle Box of Pursuit. Called when an enemy fully evades this player's attack.
    /// </summary>
    private void CheckForPursuit(DamageEvent damageEvent)
    {
        if (
            GetPuzzleBoxSkill(damageEvent) is not { } skill
            || TryTriggerSigilTrinket(skill, SigilTrinketDualWieldMissileEffect.Pursuit) == null
        )
        {
            return;
        }

        _pursuitReady = true;
        UpdateVitalDelta(Stamina, LastAttackStaminaCost);

        SendSigilTrinketMessage(
            $"Sigil Puzzle Box of Pursuit returns {LastAttackStaminaCost} stamina, and your next attack can't be evaded!"
        );
    }

    /// <summary>
    /// Sigil Puzzle Box of Pursuit: true if it stops this attack from being evaded, which uses it up
    /// </summary>
    public bool TryUsePursuit()
    {
        var wasReady = _pursuitReady;
        _pursuitReady = false;
        return wasReady;
    }

    /// <summary>
    /// Sigil Goggles of Precision: returns true if this player's glancing blow becomes a full hit
    /// </summary>
    public bool TryTurnGlancingBlowIntoHit()
    {
        if (TryTriggerSigilTrinket(Skill.Perception, SigilTrinketPerceptionEffect.Precision) == null)
        {
            return false;
        }

        SendSigilTrinketMessage("Sigil Goggles of Precision turned a glancing blow into a full hit!");

        return true;
    }

    /// <summary>
    /// Sigil Puzzle Box of Longshot: the damage multiplier for a shot that's about to hit
    /// </summary>
    public float GetLongshotDamageMod(DamageEvent damageEvent, Creature target)
    {
        if (damageEvent.CombatType != CombatType.Missile || GetPuzzleBoxSkill(damageEvent) != Skill.Bow)
        {
            return 1.0f;
        }

        var bonus = SigilTrinketEvent.GetLongshotBonus(GetDistance(target));

        if (bonus <= 0.0f || TryTriggerSigilTrinket(Skill.Bow, SigilTrinketMissileEffect.Longshot) == null)
        {
            return 1.0f;
        }

        SendSigilTrinketMessage($"Sigil Puzzle Box of Longshot increases your damage by {Math.Round(bonus * 100)}%!");

        return 1.0f + bonus;
    }

    /// <summary>
    /// Sigil Puzzle Box of Flurry: a power attack with either hand is followed by two strikes from the off-hand weapon
    /// </summary>
    private void CheckForFlurry(Creature target)
    {
        if (!IsDualWieldAttack || GetPowerAccuracyBar() <= 0.5f || !target.IsAlive)
        {
            return;
        }

        var offhandWeapon = GetDualWieldWeapon();

        if (
            offhandWeapon == null
            || TryTriggerSigilTrinket(Skill.DualWield, SigilTrinketDualWieldEffect.Flurry) == null
        )
        {
            return;
        }

        SendSigilTrinketMessage("Sigil Puzzle Box of Flurry follows up with your off-hand weapon!");

        // the damage is worked out with whichever weapon the current swing uses
        var swingUsesMainHand = DualWieldAlternate;
        var swingAttackType = AttackType;

        try
        {
            DualWieldAlternate = false;
            AttackType = offhandWeapon.GetAttackType(CurrentMotionState.Stance, SlashThrustToggle, true);

            for (var i = 0; i < 2; i++)
            {
                DamageTarget(target, offhandWeapon);
            }
        }
        finally
        {
            DualWieldAlternate = swingUsesMainHand;
            AttackType = swingAttackType;
        }
    }

    /// <summary>
    /// Sigil Compass of Reaping: a power attack also hits an enemy in reach that the weapon's own cleave didn't
    /// </summary>
    private void CheckForReaping(Creature target, WorldObject weapon, List<Creature> cleaved)
    {
        if (weapon is not { IsTwoHanded: true } || GetPowerAccuracyBar() <= 0.5f)
        {
            return;
        }

        var extraTarget = GetCreaturesInCleave(target, (cleaved?.Count ?? 0) + 1, CleaveCylRange, CleaveAngle)
            .FirstOrDefault(creature => cleaved == null || !cleaved.Contains(creature));

        if (
            extraTarget == null
            || TryTriggerSigilTrinket(Skill.TwoHandedCombat, SigilTrinketTwohandedCombatEffect.Reaping) == null
        )
        {
            return;
        }

        SendSigilTrinketMessage($"Sigil Compass of Reaping carries your attack through to {extraTarget.Name}!");

        DamageTarget(extraTarget, weapon, true);
    }

    // --- EXPOSE WEAKNESS ---

    /// <summary>
    /// Sigil Goggles of Exposure, Scrutiny and Guidance. Called when this player exposes a creature's weakness.
    /// </summary>
    /// <param name="spells">The debuffs that exposing it put on the target</param>
    private void CheckForSigilTrinketsOnExposeWeakness(Creature target, params Spell[] spells)
    {
        CheckForSigilTrinketOnCastEffects(target, spells[0], false, Skill.Perception, SigilTrinketPerceptionEffect.Exposure);
        CheckForScrutiny(target, spells);
        CheckForGuidance();
    }

    private void CheckForScrutiny(Creature target, Spell[] spells)
    {
        var nearbyEnemies = target
            .GetNearbyMonsters(ScrutinyRange)
            .Where(creature =>
                creature != target
                && creature.IsAlive
                && !creature.Invincible
                && CanDamage(creature)
                && CheckPKStatusVsTarget(creature, null) == null
            )
            .Take(ScrutinyTargets)
            .ToList();

        if (
            nearbyEnemies.Count == 0
            || TryTriggerSigilTrinket(Skill.Perception, SigilTrinketPerceptionEffect.Scrutiny) == null
        )
        {
            return;
        }

        SendSigilTrinketMessage(
            $"Sigil Goggles of Scrutiny exposes the same weakness on {string.Join(" and ", nearbyEnemies.Select(creature => creature.Name))}!"
        );

        foreach (var enemy in nearbyEnemies)
        {
            foreach (var spell in spells)
            {
                HandleCastSpell(spell, enemy, itemCaster: this, showMsg: false, sigilTrinketSpell: true);
            }
        }
    }

    private void CheckForGuidance()
    {
        var sigilTrinket = TryTriggerSigilTrinket(Skill.Perception, SigilTrinketPerceptionEffect.Guidance);
        if (sigilTrinket == null)
        {
            return;
        }

        var fellows = ApplySigilTrinketFellowshipBuff(
            sigilTrinket,
            SpellId.SigilTrinketCriticalChanceBoost,
            GuidanceDuration,
            $"{Name}'s Sigil Goggles of Guidance boosts your critical chance!",
            SpellCategory.SigilTrinketGuidance
        );

        SendSigilTrinketMessage($"Sigil Goggles of Guidance boosts critical chance for {DescribeFellows(fellows)}!");
    }
}
