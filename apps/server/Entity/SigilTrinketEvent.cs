using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Common;
using ACE.Entity.Enum;
using ACE.Server.Entity.Actions;
using ACE.Server.Factories.Tables;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.WorldObjects;
using Serilog;

namespace ACE.Server.Entity;

public class SigilTrinketEvent
{
    private readonly ILogger _log = Log.ForContext<SigilTrinketEvent>();

    // General variables
    public bool OnCrit;
    public Skill Skill;
    public Enum EffectId;
    private List<string> _effectsUsed = new List<string>();
    public Player Player;
    public WorldObject Target;

    // OnCast variables
    public Spell TriggerSpell;
    public bool IsWeaponSpell;
    public Creature CreatureToCastSpellFrom;
    public WorldObject SpellSource;

    // OnAttack variables
    public DamageEvent DamageEvent;

    // OnSpellHitReceived variables
    public int SpellDamageReceived;

    /// <summary>
    /// The multiplier for the spell damage received, from Sigil Top of Absorption
    /// </summary>
    public float SpellDamageReductionMod = 1.0f;

    /// <summary>
    /// Check equipped Sigil Trinket to see if any have a relevant effect for the trigger action
    /// </summary>
    public bool HasReadySigilTrinketEffect(SigilTrinket sigilTrinket)
    {
        if (sigilTrinket.Structure < 1)
        {
            return false;
        }

        if (!SigilTrinketValidationChecks(sigilTrinket))
        {
            return false;
        }

        if (!SigilTrinketCooldownChecks(sigilTrinket))
        {
            return false;
        }

        // Desperation doubles the trigger chance while the wearer's health is low
        var rollAgainstTrigger = ThreadSafeRandom.Next(0.0f, 1.0f);
        if (TrinketTinkering.EffectiveTriggerChance(sigilTrinket, Player) < rollAgainstTrigger)
        {
            return false;
        }

        // This trinket's trigger successfully occurred. Add the effect ID to a list to prevent other equipped trinkets with the same effect from triggering for this spell.
        _effectsUsed.Add(EffectId.ToString());

        sigilTrinket.DecreaseStructure(1, Player);

        // Siphon gives back the vitals the trinket reserves
        TrinketTinkering.ApplySiphon(sigilTrinket, Player);

        // Echo: a chance this trigger doesn't start the cooldown
        if (TrinketTinkering.RollEcho(sigilTrinket))
        {
            Player.Session.Network.EnqueueSend(
                new GameMessageSystemChat($"Your {sigilTrinket.Name} echoes, and is ready again!", ChatMessageType.Magic)
            );
            return true;
        }

        sigilTrinket.NextTrinketTriggerTime = Time.GetUnixTime() + sigilTrinket.CooldownDuration ?? 20.0;
        sigilTrinket.StartCooldown(Player);

        // Also stamp the player with a cooldown time for each slot, to prevent swapping trinkets to bypass cooldown.
        switch (sigilTrinket.SigilTrinketColor)
        {
            case (int)SigilTrinketColor.Blue:
                Player.NextTriggerTimeBlue = Time.GetUnixTime() + sigilTrinket.CooldownDuration ?? 20.0;
                break;
            case (int)SigilTrinketColor.Yellow:
                Player.NextTriggerTimeYellow = Time.GetUnixTime() + sigilTrinket.CooldownDuration ?? 20.0;
                break;
            case (int)SigilTrinketColor.Red:
                Player.NextTriggerTimeRed = Time.GetUnixTime() + sigilTrinket.CooldownDuration ?? 20.0;
                break;
        }

        return true;
    }

    public void StartSigilTrinketEffect(SigilTrinket sigilTrinket)
    {
        if (sigilTrinket.SigilTrinketEffectId == null)
        {
            return;
        }

        sigilTrinket.TriggerSpell = TriggerSpell;
        sigilTrinket.IsWeaponSpell = IsWeaponSpell;
        sigilTrinket.SigilTrinketTarget = Target;

        var skillsToCheck = GetAllowedSkills(sigilTrinket).ToList();
        if (skillsToCheck.Count == 0)
        {
            _log.Error("StartSigilTrinketEffect({SigilTrinket}) - No allowed skills found.", sigilTrinket.Name);
            return;
        }
        
        switch (Skill, EffectId)
        {
            case (Skill.LifeMagic, SigilTrinketLifeMagicEffect.CastVuln):
            case (Skill.LifeMagic, SigilTrinketLifeMagicEffect.CastProt):
            case (Skill.LifeMagic, SigilTrinketLifeMagicEffect.CastItemBuff):
            case (Skill.LifeMagic, SigilTrinketLifeMagicEffect.CastVitalRate):
                CastSigilTrinketSpell(sigilTrinket, true);
                break;

            case (Skill.LifeMagic, SigilTrinketLifeWarMagicEffect.Duplicate):
            case (Skill.WarMagic, SigilTrinketLifeWarMagicEffect.Duplicate):
                // the same spell at the same level: looking the level up would drop those that aren't in
                // SpellLevelProgression, like Martyr's
                sigilTrinket.SigilTrinketCastSpellId = sigilTrinket.TriggerSpell.Id;
                CastSigilTrinketSpell(sigilTrinket, false);
                break;

            case (Skill.WarMagic, SigilTrinketWarMagicEffect.Detonate):
                sigilTrinket.SigilTrinketCastSpellId = DetonateSpellId(sigilTrinket.TriggerSpell);
                sigilTrinket.SpellIntensityMultiplier = AoeSpellIntensity(sigilTrinket.TriggerSpell);
                sigilTrinket.CreatureToCastSpellFrom = CreatureToCastSpellFrom;

                if (sigilTrinket.SigilTrinketCastSpellId != null)
                {
                    CastSigilTrinketSpell(sigilTrinket, false);
                }
                break;

            case (Skill.WarMagic, SigilTrinketWarMagicEffect.Crushing):
                CastSigilTrinketSpell(sigilTrinket, true);
                break;

            case (Skill.LifeMagic, SigilTrinketLifeWarMagicEffect.Intensity):
            case (Skill.WarMagic, SigilTrinketLifeWarMagicEffect.Intensity):
            case (Skill.VoidMagic, SigilTrinketLifeWarMagicEffect.Intensity):
                if (sigilTrinket.SigilTrinketIntensity != null)
                {
                    sigilTrinket.TriggerSpell.SpellPowerMod = (float)sigilTrinket.SigilTrinketIntensity + 1;
                    Player.Session.Network.EnqueueSend(
                        new GameMessageSystemChat(
                            $"Sigil Scarab of Intensity increased the spell's intensity by " +
                            $"{Math.Round((sigilTrinket.SigilTrinketIntensity ?? 1) * 100, 0)}%!",
                            ChatMessageType.Magic
                        )
                    );
                }
                break;

            case (Skill.LifeMagic, SigilTrinketLifeWarMagicEffect.Shielding):
            case (Skill.WarMagic, SigilTrinketLifeWarMagicEffect.Shielding):
            case (Skill.VoidMagic, SigilTrinketLifeWarMagicEffect.Shielding):
                CastSigilTrinketSpell(sigilTrinket, true);
                break;

            case (Skill.TwoHandedCombat, SigilTrinketShieldTwohandedCombatEffect.Might):
            case (Skill.Shield, SigilTrinketShieldTwohandedCombatEffect.Might):
                if (DamageEvent is null)
                {
                    _log.Error("StartSigilTrinketEffect({SigilTrinket}) - DamageEvent is null for Compass of Might case.", sigilTrinket.Name);
                    break;
                }

                DamageEvent.ForceCriticalFromTrinket();

                Player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"Sigil Compass of Might coverted a normal hit into a critical hit!",
                        ChatMessageType.CombatSelf
                    )
                );
                break;

            case (Skill.TwoHandedCombat, SigilTrinketShieldTwohandedCombatEffect.Aggression):
            case (Skill.Shield, SigilTrinketShieldTwohandedCombatEffect.Aggression):
                if (Target is Creature creatureTargetAgg)
                {
                    creatureTargetAgg.DoubleThreatFromNextAttackTargets.Add(Player);

                    Player.Session.Network.EnqueueSend(
                        new GameMessageSystemChat(
                            $"Sigil Compass of Aggression doubled the amount of threat your attack produced against your target!",
                            ChatMessageType.CombatSelf
                        )
                    );
                }
                break;

            case (Skill.DualWield, SigilTrinketDualWieldMissileEffect.Assailment):
            case (Skill.Bow, SigilTrinketDualWieldMissileEffect.Assailment):
                CastSigilTrinketSpell(sigilTrinket, true);

                Player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"Sigil Puzzle Box of Assailment boosts your critical damage!",
                        ChatMessageType.CombatSelf
                    )
                );
                break;

            case (Skill.DualWield, SigilTrinketDualWieldMissileEffect.SwiftKiller):
            case (Skill.Bow, SigilTrinketDualWieldMissileEffect.SwiftKiller):
                CastSigilTrinketSpell(sigilTrinket, true);

                Player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"Sigil Puzzle Box of Swift Killer boosts your attack speed!",
                        ChatMessageType.CombatSelf
                    )
                );
                break;

            case (Skill.Deception, SigilTrinketDeceptionEffect.Treachery):
                if (DamageEvent is null)
                {
                    _log.Error("StartSigilTrinketEffect({SigilTrinket}) - DamageEvent is null for Goggles of Treachery case.", sigilTrinket.Name);
                    break;
                }

                DamageEvent.AddTrinketCriticalDamageBonus(1.0f);

                Player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"Sigil Goggles of Treachery doubled your critical damage!",
                        ChatMessageType.CombatSelf
                    )
                );
                break;

            case (Skill.PhysicalDefense, SigilTrinketPhysicalDefenseEffect.Evasion):
                if (DamageEvent is null)
                {
                    _log.Error("StartSigilTrinketEffect({SigilTrinket}) - DamageEvent is null for Pocket Watch of Evasion case.", sigilTrinket.Name);
                    break;
                }

                DamageEvent.ImproveEvasionFromTrinket();

                Player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        DamageEvent.Evaded
                            ? "Sigil Pocket Watch of Evasion converted a glancing blow into a full evade!"
                            : "Sigil Pocket Watch of Evasion converted a hit into a glancing blow!",
                        ChatMessageType.CombatSelf
                    )
                );
                break;

            case (Skill.MagicDefense, SigilTrinketMagicDefenseEffect.Absorption):
                if (Target is null)
                {
                    _log.Error("StartSigilTrinketEffect({SigilTrinket}) - Target is null for Top of Absorption case.", sigilTrinket.Name);
                    break;
                }

                const float spellDamageReductionMod = 0.5f;

                SpellDamageReductionMod = spellDamageReductionMod;

                var damageReduced = Convert.ToUInt32(SpellDamageReceived * (1 - spellDamageReductionMod));
                Player.UpdateVitalDelta(Player.Mana, damageReduced);

                Player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"Sigil Top of Absorption converted {damageReduced} spell damage into mana!",
                        ChatMessageType.Magic
                    )
                );
                break;

            case (Skill.Perception, SigilTrinketPerceptionEffect.Exposure):
                CastSigilTrinketSpell(sigilTrinket, true);

                Player.Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        $"Sigil Goggles of Exposure boosts your critical chance!",
                        ChatMessageType.CombatSelf
                    )
                );
                break;

            case (Skill.Deception, SigilTrinketDeceptionEffect.Avoidance):
                if (Target is Creature creatureTarget)
                {
                    creatureTarget.SkipThreatFromNextAttackTargets.Add(Player);

                    Player.Session.Network.EnqueueSend(
                        new GameMessageSystemChat(
                            $"Sigil Goggles of Avoidance prevented your attack from adding threat to your target!",
                            ChatMessageType.CombatSelf
                        )
                    );
                }
                break;
        }
    }

    /// <summary>
    /// Prepare a spell to be cast, using the CastSpelId on the sigil trinket.
    /// </summary>
    private void CastSigilTrinketSpell(SigilTrinket sigilTrinket, bool useProgression = true)
    {
        var castSpellLevel1IdsToCastSet = new HashSet<SpellId>();

        if (IsLeveledByWeapon(EffectId))
        {
            sigilTrinket.SpellLevel = (uint)DamageFormulas.GetWeaponMasterTier(Player.GetEquippedWeapon()?.Tier);
        }
        else if (sigilTrinket.TriggerSpell is not null)
        {
            sigilTrinket.SpellLevel = sigilTrinket.TriggerSpell.Level;
        }

        var skillsToCheck = GetAllowedSkills(sigilTrinket).ToList();

        if (skillsToCheck.Count == 0)
        {
            _log.Error("CastSigilTrinketSpell({SigilTrinket}) - No allowed skills found.", sigilTrinket.Name);
            return;
        }

        switch (Skill, EffectId)
        {
            case (Skill.LifeMagic, SigilTrinketLifeMagicEffect.CastVitalRate):
                switch (sigilTrinket.TriggerSpell.Category)
                {
                    case SpellCategory.HealthRaising:
                    case SpellCategory.HealingRaising:
                        castSpellLevel1IdsToCastSet.Add(SpellId.RegenerationOther1);
                        break;
                    case SpellCategory.StaminaRaising:
                        castSpellLevel1IdsToCastSet.Add(SpellId.RejuvenationOther1);
                        break;
                    case SpellCategory.ManaRaising:
                        castSpellLevel1IdsToCastSet.Add(SpellId.ManaRenewalOther1);
                        break;
                    case SpellCategory.HealthLowering:
                        castSpellLevel1IdsToCastSet.Add(SpellId.FesterOther1);
                        break;
                    case SpellCategory.StaminaLowering:
                        castSpellLevel1IdsToCastSet.Add(SpellId.ExhaustionOther1);
                        break;
                    case SpellCategory.ManaLowering:
                        castSpellLevel1IdsToCastSet.Add(SpellId.ManaDepletionOther1);
                        break;
                    default:
                        break;
                }
                break;

            case (Skill.LifeMagic, SigilTrinketLifeMagicEffect.CastItemBuff):
                switch (sigilTrinket.TriggerSpell.Category)
                {
                    case SpellCategory.HealthRaising:
                    case SpellCategory.HealingRaising:
                        castSpellLevel1IdsToCastSet.Add(SpellId.DefenderOther1);
                        break;
                    case SpellCategory.StaminaRaising:
                        castSpellLevel1IdsToCastSet.Add(SpellId.BloodDrinkerOther1);
                        break;
                    case SpellCategory.ManaRaising:
                        castSpellLevel1IdsToCastSet.Add(SpellId.SpiritDrinkerOther1);
                        break;
                    default:
                        break;
                }
                break;

            case (Skill.LifeMagic, SigilTrinketLifeMagicEffect.CastProt):
                if (Target is not Creature targetCreature)
                {
                    break;
                }

                castSpellLevel1IdsToCastSet.Add(SpellId.ArmorOther1);

                var recentDamageTakenTypes = targetCreature.RecentDamageTypesTaken;

                if (recentDamageTakenTypes.Count == 0)
                {
                    break;
                }

                foreach (var damageTakenType in recentDamageTakenTypes)
                {
                    switch (damageTakenType)
                    {
                        case DamageType.Slash:
                            castSpellLevel1IdsToCastSet.Add(SpellId.BladeProtectionOther1);
                            break;
                        case DamageType.Pierce:
                            castSpellLevel1IdsToCastSet.Add(SpellId.PiercingProtectionOther1);
                            break;
                        case DamageType.Bludgeon:
                            castSpellLevel1IdsToCastSet.Add(SpellId.BludgeonProtectionOther1);
                            break;
                        case DamageType.Acid:
                            castSpellLevel1IdsToCastSet.Add(SpellId.AcidProtectionOther1);
                            break;
                        case DamageType.Fire:
                            castSpellLevel1IdsToCastSet.Add(SpellId.FireProtectionOther1);
                            break;
                        case DamageType.Cold:
                            castSpellLevel1IdsToCastSet.Add(SpellId.ColdProtectionOther1);
                            break;
                        case DamageType.Electric:
                            castSpellLevel1IdsToCastSet.Add(SpellId.LightningProtectionOther1);
                            break;
                        default:
                            continue;
                    }
                }
                break;

            case (Skill.LifeMagic, SigilTrinketLifeMagicEffect.CastVuln):
                if (Target is not Creature targetCreatureVuln)
                {
                    break;
                }

                var targetWeakestResistances = targetCreatureVuln.WeakestResistances;

                if (targetWeakestResistances.Count == 0)
                {
                    break;
                }

                foreach (var elementalWeakness in targetWeakestResistances)
                {
                    switch (elementalWeakness)
                    {
                        case DamageType.Slash:
                            castSpellLevel1IdsToCastSet.Add(SpellId.BladeVulnerabilityOther1);
                            break;
                        case DamageType.Pierce:
                            castSpellLevel1IdsToCastSet.Add(SpellId.PiercingVulnerabilityOther1);
                            break;
                        case DamageType.Bludgeon:
                            castSpellLevel1IdsToCastSet.Add(SpellId.BludgeonVulnerabilityOther1);
                            break;
                        case DamageType.Acid:
                            castSpellLevel1IdsToCastSet.Add(SpellId.AcidVulnerabilityOther1);
                            break;
                        case DamageType.Fire:
                            castSpellLevel1IdsToCastSet.Add(SpellId.FireVulnerabilityOther1);
                            break;
                        case DamageType.Cold:
                            castSpellLevel1IdsToCastSet.Add(SpellId.ColdVulnerabilityOther1);
                            break;
                        case DamageType.Electric:
                            castSpellLevel1IdsToCastSet.Add(SpellId.LightningVulnerabilityOther1);
                            break;
                        default:
                            continue;
                    }
                }
                break;

            case (Skill.WarMagic, SigilTrinketWarMagicEffect.Crushing):
                castSpellLevel1IdsToCastSet.Add(SpellId.SigilTrinketCriticalDamageBoost);
                break;

            case (Skill.Perception, SigilTrinketPerceptionEffect.Exposure):
                castSpellLevel1IdsToCastSet.Add(SpellId.SigilTrinketCriticalChanceBoost);
                break;

            case (Skill.LifeMagic, SigilTrinketLifeWarMagicEffect.Shielding):
            case (Skill.WarMagic, SigilTrinketLifeWarMagicEffect.Shielding):
            case (Skill.VoidMagic, SigilTrinketLifeWarMagicEffect.Shielding):
                castSpellLevel1IdsToCastSet.Add(SpellId.SigilTrinketShield1);
                break;

            case (Skill.DualWield, SigilTrinketDualWieldMissileEffect.Assailment):
            case (Skill.Bow, SigilTrinketDualWieldMissileEffect.Assailment):
                castSpellLevel1IdsToCastSet.Add(SpellId.SigilTrinketCriticalDamageBoost);
                break;

            case (Skill.DualWield, SigilTrinketDualWieldMissileEffect.SwiftKiller):
            case (Skill.Bow, SigilTrinketDualWieldMissileEffect.SwiftKiller):
                castSpellLevel1IdsToCastSet.Add(SpellId.SwiftKillerSelf1);
                break;

            default:
                if (sigilTrinket.SigilTrinketCastSpellId != null)
                {
                    castSpellLevel1IdsToCastSet.Add((SpellId)sigilTrinket.SigilTrinketCastSpellId);
                }
                break;
        }
        

        var castSpellLevel1IdsToCast = castSpellLevel1IdsToCastSet.ToList();
        if (castSpellLevel1IdsToCast.Count == 0)
        {
            return;
        }

        foreach (var castSpellLevel1Id in castSpellLevel1IdsToCast)
        {
            SpellId castSpellId;
            if (useProgression && sigilTrinket.SpellLevel != null)
            {
                castSpellId = SpellLevelProgression.GetSpellAtLevel(castSpellLevel1Id, (int)sigilTrinket.SpellLevel, true);
                if (castSpellId == SpellId.Undef)
                {
                    return;
                }
            }
            else
            {
                castSpellId = castSpellLevel1Id;
            }

            // Determine delay by checking allowed skills; default 0.5
            var delay = 0.5;
            foreach (var skill in skillsToCheck)
            {
                if (skill == Skill.LifeMagic && sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketLifeMagicEffect.CastVitalRate)
                {
                    delay = 1.0;
                    break;
                }
                if (skill == Skill.WarMagic && sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketWarMagicEffect.Detonate)
                {
                    if (sigilTrinket.CreatureToCastSpellFrom != null)
                    {
                        delay = 0.0;
                    }
                    break;
                }
            }

            CreateSigilTrinketSpell(sigilTrinket, castSpellId, delay);
        }
    }

    /// <summary>
    /// Create the prepared spell in the world, decrease trinket structure, and start cooldown.
    /// </summary>
    private void CreateSigilTrinketSpell(SigilTrinket sigilTrinket, SpellId castSpellId, double delay)
    {
        var castSpell = new Spell(castSpellId)
        {
            SpellPowerMod = sigilTrinket.SpellIntensityMultiplier,
            SpellStatModVal = sigilTrinket.SpellStatModValMultiplier,
            // Lingering makes the trinket's spells last longer
            SpellDurationMod = TrinketTinkering.HasImbue(sigilTrinket, SigilTrinketImbue.Lingering)
                ? TrinketTinkering.LingeringDurationMod
                : 1.0f
        };

        switch (EffectId)
        {
            case SigilTrinketDualWieldMissileEffect.SwiftKiller:
                castSpell.SpellDurationMod *= DurationModFor(new Spell(castSpellId).Duration, SwiftKillerDuration);
                castSpell.SpellStatModVal *= SwiftKillerStrength;
                castSpell.CategoryOverride = SpellCategory.SigilTrinketSwiftKiller;
                break;

            case SigilTrinketPerceptionEffect.Exposure:
                castSpell.SpellDurationMod *= ExposureDurationMod;
                castSpell.SpellStatModVal *= ExposureStrength;
                break;

            // a copy of Martyr's costs nothing and hits as hard as the original, which hasn't been paid for yet
            case SigilTrinketLifeWarMagicEffect.Duplicate when castSpell.MetaSpellType == SpellType.LifeProjectile:
                castSpell.PaidLifeProjectileDamage = WorldObject.GetLifeProjectileCost(Player, castSpell);
                break;
        }

        var spellChain = new ActionChain();
        spellChain.AddDelaySeconds(delay);
        spellChain.AddAction(
            Player,
            () =>
            {
                // Detonate
                if (sigilTrinket.CreatureToCastSpellFrom != null)
                {
                    Player.CreateSigilSpellProjectilesFromTarget(castSpell, sigilTrinket.CreatureToCastSpellFrom);
                }
                else if (IsSelfBuff(EffectId))
                {
                    Player.CreateSigilPlayerSpell(Player, castSpell, sigilTrinket.IsWeaponSpell);
                }
                // the copy of a fellowship spell reaches the same fellows as the original
                else if (EffectId is SigilTrinketLifeWarMagicEffect.Duplicate && castSpell.IsFellowshipSpell)
                {
                    Player.CastOnFellows(castSpell, sigilTrinket.IsWeaponSpell, sigilTrinketSpell: true);
                }
                // Trigger spells affect all targets of fellowship boost spells
                else if (sigilTrinket.TriggerSpell is {IsFellowshipSpell: true} && Player.Fellowship?.TotalMembers > 1)
                {
                    foreach (var fellowshipMember in Player.Fellowship.GetFellowshipMembers())
                    {
                        Player.CreateSigilPlayerSpell(fellowshipMember.Value, castSpell, sigilTrinket.IsWeaponSpell);
                    }
                }
                else if (sigilTrinket.TriggerSpell is {IsSelfTargeted: true})
                {
                    Player.CreateSigilPlayerSpell(Player, castSpell, sigilTrinket.IsWeaponSpell);
                }
                else
                {
                    Player.CreateSigilPlayerSpell(sigilTrinket.SigilTrinketTarget, castSpell, sigilTrinket.IsWeaponSpell);
                }

            }
        );

        spellChain.EnqueueChain();
    }

    /// <summary>
    /// Seconds the Puzzle Box of Swift Killer's buff lasts, before Lingering. It casts the ordinary Swift Killer spells,
    /// which have their own duration.
    /// </summary>
    internal const double SwiftKillerDuration = 10.0;

    /// <summary>
    /// The share of the Swift Killer spell's attack speed the Puzzle Box gives. It has its own spell category, so it adds to
    /// a weapon's own Swift Killer. In the same one, it would replace a weaker spell that gives more speed.
    /// </summary>
    internal const float SwiftKillerStrength = 0.5f;

    /// <summary>
    /// The Goggles of Exposure's buff against the spell it casts: 10% critical chance for 15 seconds, from 5% for 10
    /// </summary>
    internal const float ExposureStrength = 2.0f;
    internal const float ExposureDurationMod = 1.5f;

    internal const float BracingHealthThreshold = 0.20f;
    internal const float BracingDamageMod = 0.25f;
    internal const float GritStaminaShare = 0.10f;
    internal const float LongshotMinDistance = 5.0f;
    internal const float LongshotMaxDistance = 30.0f;
    internal const float LongshotMaxBonus = 0.5f;

    internal static bool IsBracingHit(float damage, uint maxHealth)
    {
        return damage > maxHealth * BracingHealthThreshold;
    }

    /// <summary>
    /// The protection spell against an element, or null for any other type of damage
    /// </summary>
    internal static (SpellId Protection, string Element)? GetElementalProtection(DamageType damageType)
    {
        return damageType switch
        {
            _ when damageType.HasFlag(DamageType.Acid) => (SpellId.AcidProtectionSelf1, "acid"),
            _ when damageType.HasFlag(DamageType.Cold) => (SpellId.ColdProtectionSelf1, "cold"),
            _ when damageType.HasFlag(DamageType.Fire) => (SpellId.FireProtectionSelf1, "fire"),
            _ when damageType.HasFlag(DamageType.Electric) => (SpellId.LightningProtectionSelf1, "lightning"),
            _ => null
        };
    }

    internal static float GetLongshotBonus(float distance)
    {
        return distance < LongshotMinDistance
            ? 0.0f
            : LongshotMaxBonus * Math.Min(distance / LongshotMaxDistance, 1.0f);
    }

    /// <summary>
    /// The duration multiplier that makes a spell last this many seconds
    /// </summary>
    internal static float DurationModFor(double currentDuration, double seconds)
    {
        return currentDuration > 0 ? (float)(seconds / currentDuration) : 1.0f;
    }

    private uint? DetonateSpellId(Spell spell)
    {
        var element = spell.DamageType;

        switch (element)
        {
            case DamageType.Slash:
                return (uint)SpellId.BladeRing;
            case DamageType.Pierce:
                return (uint)SpellId.ForceRing;
            case DamageType.Bludgeon:
                return (uint)SpellId.ShockwaveRing;
            case DamageType.Acid:
                return (uint)SpellId.AcidRing;
            case DamageType.Fire:
                return (uint)SpellId.FlameRing;
            case DamageType.Cold:
                return (uint)SpellId.FrostRing;
            case DamageType.Electric:
                return (uint)SpellId.LightningRing;
        }

        _log.Error("Damage type not found for {spell}.", spell);

        return null;
    }

    private float AoeSpellIntensity(Spell spell)
    {
        switch (spell.Level)
        {
            default:
                return 0.2f;
            case 2:
                return 0.4f;
            case 3:
                return 0.6f;
            case 4:
                return 0.8f;
            case 5:
                return 1.0f;
            case 6:
                return 1.25f;
            case 7:
                return 1.5f;
        }
    }

    // --- VALIDATION CHECKS ---
    internal bool SigilTrinketValidationChecks(SigilTrinket sigilTrinket)
    {
        var effectEnum = GetEffectIdEnum(sigilTrinket);

        if (effectEnum is null || EffectId is null)
        {
            return false;
        }

        if (sigilTrinket.SigilTrinketEffectId is null || effectEnum.ToString() != EffectId.ToString())
        {
            return false;
        }
        
        // Validate that the triggering Skill is allowed by the trinket (supports AllowedSpecializedSkills list).
        // Void Magic casts are always a valid trigger for the shared Life/War scarabs, without adding Void
        // Magic as a wield-eligibility skill - AllowedSpecializedSkills (and thus the wear requirement checked in
        // Player_Inventory.cs) stays Life/War only.
        var allowedSkills = GetAllowedSkills(sigilTrinket).ToList();
        var isVoidTriggerForLifeWarScarab =
            Skill == Skill.VoidMagic && effectEnum is SigilTrinketLifeWarMagicEffect;
        var skillMatches = isVoidTriggerForLifeWarScarab || (allowedSkills.Count > 0 && allowedSkills.Contains(Skill));

        if (!skillMatches)
        {
            return false;
        }

        // Check if another trinket with the same effect is already in the process of activating
        if (_effectsUsed.Contains(EffectId.ToString()))
        {
            return false;
        }

        // CHECK CONDITIONS OF EACH TRINKET TYPE
        switch (Skill, EffectId)
        {
            case (Skill.LifeMagic, SigilTrinketLifeMagicEffect.CastVuln):
                return IsValidForCastVuln(sigilTrinket);

            case (Skill.LifeMagic, SigilTrinketLifeMagicEffect.CastProt):
                return IsValidForCastProt(sigilTrinket);

            case (Skill.LifeMagic, SigilTrinketLifeMagicEffect.CastItemBuff):
                return IsValidForCastItemBuff(sigilTrinket);

            case (Skill.LifeMagic, SigilTrinketLifeMagicEffect.CastVitalRate):
                return IsValidForCastVitalRate(sigilTrinket);

            case (Skill.LifeMagic, SigilTrinketLifeWarMagicEffect.Intensity):
            case (Skill.WarMagic, SigilTrinketLifeWarMagicEffect.Intensity):
            case (Skill.VoidMagic, SigilTrinketLifeWarMagicEffect.Intensity):
                return IsValidForIntensity(sigilTrinket);

            case (Skill.LifeMagic, SigilTrinketLifeWarMagicEffect.Shielding):
            case (Skill.WarMagic, SigilTrinketLifeWarMagicEffect.Shielding):
            case (Skill.VoidMagic, SigilTrinketLifeWarMagicEffect.Shielding):
                return IsValidForShield(sigilTrinket);

            case (Skill.LifeMagic, SigilTrinketLifeWarMagicEffect.Reduction):
            case (Skill.WarMagic, SigilTrinketLifeWarMagicEffect.Reduction):
                return IsValidForReduction(sigilTrinket);

            case (Skill.LifeMagic, SigilTrinketLifeWarMagicEffect.Duplicate):
            case (Skill.WarMagic, SigilTrinketLifeWarMagicEffect.Duplicate):
                return IsValidForDuplicate();

            case (Skill.WarMagic, SigilTrinketWarMagicEffect.Detonate):
                return IsValidForDetonate(sigilTrinket);

            case (Skill.WarMagic, SigilTrinketWarMagicEffect.Crushing):
                return IsValidForCrushing(sigilTrinket);

            case (Skill.TwoHandedCombat, SigilTrinketShieldTwohandedCombatEffect.Might):
            case (Skill.Shield, SigilTrinketShieldTwohandedCombatEffect.Might):
                return IsValidForMight(sigilTrinket);

            case (Skill.TwoHandedCombat, SigilTrinketShieldTwohandedCombatEffect.Aggression):
            case (Skill.Shield, SigilTrinketShieldTwohandedCombatEffect.Aggression):
                return IsValidForAggression(sigilTrinket);

            case (Skill.DualWield, SigilTrinketDualWieldMissileEffect.Assailment):
            case (Skill.Bow, SigilTrinketDualWieldMissileEffect.Assailment):
                return IsValidForAssailment(sigilTrinket);

            case (Skill.DualWield, SigilTrinketDualWieldMissileEffect.SwiftKiller):
            case (Skill.Bow, SigilTrinketDualWieldMissileEffect.SwiftKiller):
                return IsValidForSwiftKiller(sigilTrinket);

            case (Skill.Deception, SigilTrinketDeceptionEffect.Treachery):
                return IsValidForTreachery(sigilTrinket);

            case (Skill.PhysicalDefense, SigilTrinketPhysicalDefenseEffect.Evasion):
                return IsValidForEvasion(sigilTrinket);

            case (Skill.MagicDefense, SigilTrinketMagicDefenseEffect.Absorption):
                return IsValidForAbsorption(sigilTrinket);

            case (Skill.Perception, SigilTrinketPerceptionEffect.Exposure):
                return IsValidForExposure(sigilTrinket);

            case (Skill.Deception, SigilTrinketDeceptionEffect.Avoidance):
                return IsValidForAvoidance(sigilTrinket);
        }

        return IsCheckedByCaller(EffectId);
    }

    /// <summary>
    /// Whether the effect is one of those in Player_SigilTrinketEffects.cs, which checks its conditions before it tries to
    /// trigger a trinket
    /// </summary>
    internal static bool IsCheckedByCaller(Enum effectId)
    {
        return effectId
            is SigilTrinketShieldTwohandedCombatEffect.Rallying
                or SigilTrinketShieldEffect.Bastion
                or SigilTrinketTwohandedCombatEffect.Reaping
                or SigilTrinketDualWieldMissileEffect.Pursuit
                or SigilTrinketDualWieldEffect.Flurry
                or SigilTrinketMissileEffect.Longshot
                or SigilTrinketPhysicalDefenseEffect.Bracing
                or SigilTrinketPhysicalDefenseEffect.Grit
                or SigilTrinketPhysicalDefenseEffect.Reflexes
                or SigilTrinketMagicDefenseEffect.Negation
                or SigilTrinketMagicDefenseEffect.Attunement
                or SigilTrinketMagicDefenseEffect.Retribution
                or SigilTrinketPerceptionEffect.Precision
                or SigilTrinketPerceptionEffect.Scrutiny
                or SigilTrinketPerceptionEffect.Guidance
                or SigilTrinketDeceptionEffect.Misdirection
                or SigilTrinketDeceptionEffect.Shadows;
    }

    private Enum GetEffectIdEnum(SigilTrinket sigilTrinket)
    {
        if (sigilTrinket.SigilTrinketEffectId is null)
        {
            return null;
        }

        var allowedSkills = GetAllowedSkills(sigilTrinket).ToList();
        var multiSkill = allowedSkills.Count > 1;

        switch ((multiSkill, allowedSkills[0]))
        {
            case (false, Skill.LifeMagic):
                return (SigilTrinketLifeMagicEffect)sigilTrinket.SigilTrinketEffectId;
            case (false, Skill.WarMagic):
                return (SigilTrinketWarMagicEffect)sigilTrinket.SigilTrinketEffectId;
            case (true, Skill.LifeMagic):
            case (true, Skill.WarMagic):
                return (SigilTrinketLifeWarMagicEffect)sigilTrinket.SigilTrinketEffectId;
            case (false, Skill.Shield):
                return (SigilTrinketShieldEffect)sigilTrinket.SigilTrinketEffectId;
            case (false, Skill.TwoHandedCombat):
                return (SigilTrinketTwohandedCombatEffect)sigilTrinket.SigilTrinketEffectId;
            case (true, Skill.TwoHandedCombat):
            case (true, Skill.Shield):
                return (SigilTrinketShieldTwohandedCombatEffect)sigilTrinket.SigilTrinketEffectId;
            case (false, Skill.DualWield):
                return (SigilTrinketDualWieldEffect)sigilTrinket.SigilTrinketEffectId;
            case (false, Skill.Bow):
                return (SigilTrinketMissileEffect)sigilTrinket.SigilTrinketEffectId;
            case (true, Skill.DualWield):
            case (true, Skill.Bow):
                return (SigilTrinketDualWieldMissileEffect)sigilTrinket.SigilTrinketEffectId;
            case (false, Skill.Perception):
                return (SigilTrinketPerceptionEffect)sigilTrinket.SigilTrinketEffectId;
            case (false, Skill.Deception):
                return (SigilTrinketDeceptionEffect)sigilTrinket.SigilTrinketEffectId;
            case (false, Skill.PhysicalDefense):
                return (SigilTrinketPhysicalDefenseEffect)sigilTrinket.SigilTrinketEffectId;
            case (false, Skill.MagicDefense):
                return (SigilTrinketMagicDefenseEffect)sigilTrinket.SigilTrinketEffectId;
            default: return null;
        }
    }

    private bool IsValidForCastVuln(SigilTrinket sigilTrinket)
    {
        var validSkill = GetAllowedSkills(sigilTrinket).Contains(Skill.LifeMagic);
        var validEffectId = sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketLifeMagicEffect.CastVuln;
        var validSpellCategory = SigilTrinket.LifeHarmfulTriggerSpells.Contains(TriggerSpell.Category);

        return validSkill && validEffectId && validSpellCategory && !OnCrit;
    }

    private bool IsValidForCastProt(SigilTrinket sigilTrinket)
    {
        var validSkill = GetAllowedSkills(sigilTrinket).Contains(Skill.LifeMagic);
        var validEffectId = sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketLifeMagicEffect.CastProt;
        var validSpellCategory = SigilTrinket.LifeBeneficialTriggerSpells.Contains(TriggerSpell.Category);

        return validSkill && validEffectId && validSpellCategory && !OnCrit;
    }

    private bool IsValidForCastItemBuff(SigilTrinket sigilTrinket)
    {
        var validSkill = GetAllowedSkills(sigilTrinket).Contains(Skill.LifeMagic);
        var validEffectId = sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketLifeMagicEffect.CastItemBuff;
        var validSpellCategory = SigilTrinket.LifeBeneficialTriggerSpells.Contains(TriggerSpell.Category);

        return validSkill && validEffectId && validSpellCategory && !OnCrit;
    }

    private bool IsValidForCastVitalRate(SigilTrinket sigilTrinket)
    {
        var validSkill = GetAllowedSkills(sigilTrinket).Contains(Skill.LifeMagic);
        var validEffectId = sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketLifeMagicEffect.CastVitalRate;
        var validSpellCategory = SigilTrinket.LifeBeneficialTriggerSpells.Contains(TriggerSpell.Category) || SigilTrinket.LifeHarmfulTriggerSpells.Contains(TriggerSpell.Category);

        return validSkill && validEffectId && validSpellCategory && !OnCrit;
    }

    private bool IsValidForIntensity(SigilTrinket sigilTrinket)
    {
        var validSkillLifeWar = GetAllowedSkills(sigilTrinket).Contains(Skill.LifeMagic) && GetAllowedSkills(sigilTrinket).Contains(Skill.WarMagic);

        var validEffectId = sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketLifeWarMagicEffect.Intensity;

        return validSkillLifeWar && validEffectId && !OnCrit;
    }

    private bool IsValidForShield(SigilTrinket sigilTrinket)
    {
        return !OnCrit && GetEffectIdEnum(sigilTrinket) is SigilTrinketLifeWarMagicEffect.Shielding;
    }

    private bool IsValidForReduction(SigilTrinket sigilTrinket)
    {
        var validSkillLifeWar = GetAllowedSkills(sigilTrinket).Contains(Skill.LifeMagic) && GetAllowedSkills(sigilTrinket).Contains(Skill.WarMagic);

        var validEffectId = sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketLifeWarMagicEffect.Reduction;

        return validSkillLifeWar && validEffectId && !OnCrit;
    }

    private bool IsValidForDuplicate()
    {
        return !OnCrit
            && SigilTrinket.CanDuplicate(
                Skill,
                TriggerSpell.MetaSpellType,
                TriggerSpell.Category,
                TriggerSpell.MetaSpellType == SpellType.Transfer ? TriggerSpell.TransferFlags : 0
            );
    }

    private bool IsValidForDetonate(SigilTrinket sigilTrinket)
    {
        var validSkill = GetAllowedSkills(sigilTrinket).Contains(Skill.WarMagic);
        var validEffectId = sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketWarMagicEffect.Detonate;
        var validSpellCategory = SigilTrinket.WarProjectileTriggerCategories.Contains(TriggerSpell.Category);

        return Target != null && validSkill && validEffectId && validSpellCategory && !OnCrit;
    }

    private bool IsValidForCrushing(SigilTrinket sigilTrinket)
    {
        var validSkill = GetAllowedSkills(sigilTrinket).Contains(Skill.WarMagic);
        var validEffectId = sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketWarMagicEffect.Crushing;
        var validSpellCategory = SigilTrinket.WarProjectileTriggerCategories.Contains(TriggerSpell.Category);

        return validSkill && validEffectId && validSpellCategory && OnCrit;
    }

    /// <summary>
    /// Whether this attack is one the triggering skill covers. Trinkets shared by two skills are checked once for each,
    /// and an attack only ever matches one of them, so it gets a single trigger roll.
    /// </summary>
    private bool IsAttackWithTriggerSkill()
    {
        return IsAttackWithSkill(
            Skill,
            isTwoHanded: DamageEvent.Weapon is { IsTwoHanded: true },
            hasShield: DamageEvent.Offhand is { IsShield: true },
            isMissile: DamageEvent.Weapon is { IsAmmoLauncher: true },
            isDualWield: Player is { IsDualWieldAttack: true }
        );
    }

    internal static bool IsAttackWithSkill(Skill skill, bool isTwoHanded, bool hasShield, bool isMissile, bool isDualWield)
    {
        return skill switch
        {
            Skill.TwoHandedCombat => isTwoHanded,
            Skill.Shield => hasShield && !isTwoHanded,
            Skill.Bow => isMissile,
            Skill.DualWield => isDualWield && !isMissile,
            _ => false
        };
    }

    /// <summary>
    /// Whether the effect is a buff for the wearer. These are always cast on the wearer, whatever they were fighting:
    /// aimed at the enemy, they fail on one that's immune to non-projectile magic.
    /// </summary>
    internal static bool IsSelfBuff(Enum effectId)
    {
        return effectId
            is SigilTrinketWarMagicEffect.Crushing
                or SigilTrinketLifeWarMagicEffect.Shielding
                or SigilTrinketDualWieldMissileEffect.Assailment
                or SigilTrinketDualWieldMissileEffect.SwiftKiller
                or SigilTrinketPerceptionEffect.Exposure;
    }

    /// <summary>
    /// Whether the effect's spell gets stronger with the wearer's weapon, instead of with the spell that triggered it
    /// </summary>
    internal static bool IsLeveledByWeapon(Enum effectId)
    {
        return effectId
            is SigilTrinketDualWieldMissileEffect.Assailment
                or SigilTrinketDualWieldMissileEffect.SwiftKiller
                or SigilTrinketPerceptionEffect.Exposure;
    }

    private bool IsValidForMight(SigilTrinket sigilTrinket)
    {
        if (Player.GetEquippedWeapon() == null)
        {
            return false;
        }

        var validSkillShieldTwohand = GetAllowedSkills(sigilTrinket).Contains(Skill.Shield) && GetAllowedSkills(sigilTrinket).Contains(Skill.TwoHandedCombat);
        var validEffectId = sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketShieldTwohandedCombatEffect.Might;
        var isPowerAttack = Player.GetPowerAccuracyBar() > 0.5f;

        return isPowerAttack && validSkillShieldTwohand && validEffectId && IsAttackWithTriggerSkill();
    }

    private bool IsValidForAggression(SigilTrinket sigilTrinket)
    {
        if (Player.GetEquippedWeapon() == null)
        {
            return false;
        }

        var validSkillShieldTwohand = GetAllowedSkills(sigilTrinket).Contains(Skill.Shield) && GetAllowedSkills(sigilTrinket).Contains(Skill.TwoHandedCombat);
        var validEffectId = sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketShieldTwohandedCombatEffect.Aggression;
        var isPowerAttack = Player.GetPowerAccuracyBar() > 0.5f;

        return isPowerAttack && validSkillShieldTwohand && validEffectId && IsAttackWithTriggerSkill();
    }

    private bool IsValidForAssailment(SigilTrinket sigilTrinket)
    {
        if (Player.GetEquippedWeapon() == null)
        {
            return false;
        }

        var validSkillDualWieldMissile = GetAllowedSkills(sigilTrinket).Contains(Skill.DualWield) && GetAllowedSkills(sigilTrinket).Contains(Skill.Bow);
        var validEffectId = sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketDualWieldMissileEffect.Assailment;

        if (DamageEvent.Weapon is null)
        {
            return false;
        }

        return validSkillDualWieldMissile && validEffectId && IsAttackWithTriggerSkill() && OnCrit;
    }

    private bool IsValidForSwiftKiller(SigilTrinket sigilTrinket)
    {
        if (Player.GetEquippedWeapon() == null)
        {
            return false;
        }

        var validSkillDualWieldMissile = GetAllowedSkills(sigilTrinket).Contains(Skill.DualWield) && GetAllowedSkills(sigilTrinket).Contains(Skill.Bow);
        var validEffectId = sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketDualWieldMissileEffect.SwiftKiller;
        var isPowerAttack = Player.GetPowerAccuracyBar() > 0.5f;

        if (DamageEvent.Weapon is null)
        {
            return false;
        }

        return validSkillDualWieldMissile && validEffectId && isPowerAttack && IsAttackWithTriggerSkill();
    }

    private bool IsValidForTreachery(SigilTrinket sigilTrinket)
    {
        if (Player.GetEquippedWeapon() == null)
        {
            return false;
        }

        var validSkill = GetAllowedSkills(sigilTrinket).Contains(Skill.Deception);
        var validEffectId = sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketDeceptionEffect.Treachery;

        if (DamageEvent.Weapon is null)
        {
            return false;
        }

        var isSneakAttack = false;
        if (Target is Creature creatureTarget)
        {
            var angle = creatureTarget.GetAngle(Player);
            isSneakAttack = Math.Abs(angle) > 90.0f;
        }

        return validSkill && validEffectId && isSneakAttack && OnCrit;
    }

    private bool IsValidForEvasion(SigilTrinket sigilTrinket)
    {
        if (Player.GetEquippedWeapon() == null)
        {
            return false;
        }

        var validSkill = GetAllowedSkills(sigilTrinket).Contains(Skill.PhysicalDefense);
        var validEffectId = sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketPhysicalDefenseEffect.Evasion;

        if (DamageEvent.DefenderWeapon is null)
        {
            return false;
        }

        var isHit = DamageEvent.PartialEvasion != PartialEvasion.All;

        return validSkill && validEffectId && isHit;
    }

    private bool IsValidForAbsorption(SigilTrinket sigilTrinket)
    {
        if (Player.GetEquippedWeapon() == null)
        {
            return false;
        }

        var validSkill = GetAllowedSkills(sigilTrinket).Contains(Skill.MagicDefense);
        var validEffectId = sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketMagicDefenseEffect.Absorption;

        if (Player.GetEquippedWeapon() is null)
        {
            return false;
        }

        var isHealthDamageSpell = TriggerSpell.VitalDamageType is not DamageType.Stamina and not DamageType.Mana;

        return validSkill && validEffectId && isHealthDamageSpell;
    }

    private bool IsValidForExposure(SigilTrinket sigilTrinket)
    {
        if (Player.GetEquippedWeapon() == null)
        {
            return false;
        }

        var validSkill = GetAllowedSkills(sigilTrinket).Contains(Skill.Perception);
        var validEffectId = sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketPerceptionEffect.Exposure;

        // Exposure triggers from the Expose Weakness abilities, which have no DamageEvent
        return validSkill && validEffectId;
    }

    private bool IsValidForAvoidance(SigilTrinket sigilTrinket)
    {
        if (Player.GetEquippedWeapon() == null)
        {
            return false;
        }

        var validSkill = GetAllowedSkills(sigilTrinket).Contains(Skill.Deception);
        var validEffectId = sigilTrinket.SigilTrinketEffectId == (int)SigilTrinketDeceptionEffect.Avoidance;

        if (DamageEvent.Weapon is null)
        {
            return false;
        }

        var isPowerAttack = Player.GetPowerAccuracyBar() > 0.5f;

        return validSkill && validEffectId && isPowerAttack;
    }

    //  --- COOLDOWN CHECKS ---
    private bool SigilTrinketCooldownChecks(SigilTrinket sigilTrinket)
    {
        if (sigilTrinket.NextTrinketTriggerTime > Time.GetUnixTime())
        {
            return false;
        }

        switch (sigilTrinket.SigilTrinketColor)
        {
            case (int)SigilTrinketColor.Blue:
                if (Player.NextTriggerTimeBlue > Time.GetUnixTime())
                {
                    return false;
                }
                break;
            case (int)SigilTrinketColor.Yellow:
                if (Player.NextTriggerTimeYellow > Time.GetUnixTime())
                {
                    return false;
                }
                break;
            case (int)SigilTrinketColor.Red:
                if (Player.NextTriggerTimeRed > Time.GetUnixTime())
                {
                    return false;
                }
                break;
        }

        return true;
    }

    // Helper: return allowed specialized skills or fallback to single WieldSkillType if configured.
    private IEnumerable<Skill> GetAllowedSkills(SigilTrinket sigilTrinket)
    {
        if (sigilTrinket.AllowedSpecializedSkills != null && sigilTrinket.AllowedSpecializedSkills.Count > 0)
        {
            // Expand any combined/flagged Skill entries into individual atomic skills.
            var rawList = sigilTrinket.AllowedSpecializedSkills;
            var result = new List<Skill>(rawList.Count);

            // Collect atomic Skill values (exclude zero if present)
            var atomicSkills = Enum.GetValues(typeof(Skill)).Cast<Skill>().Where(s => Convert.ToInt32(s) != 0).ToList();

            foreach (var stored in rawList)
            {
                // If the stored value is a single defined Skill enum member, add it directly.
                if (Enum.IsDefined(typeof(Skill), stored))
                {
                    if (!result.Contains(stored))
                    {
                        result.Add(stored);
                    }

                    continue;
                }

                // Otherwise treat it as a bitmask/combined value and extract matching atomic flags.
                var storedInt = Convert.ToInt32(stored);
                foreach (var atom in atomicSkills)
                {
                    var atomInt = Convert.ToInt32(atom);
                    if ((storedInt & atomInt) == atomInt && !result.Contains(atom))
                    {
                        result.Add(atom);
                    }
                }
            }

            return result;
        }

        if (sigilTrinket.WieldSkillType.HasValue && sigilTrinket.WieldSkillType.Value != 0)
        {
            return new List<Skill> { (Skill)sigilTrinket.WieldSkillType.Value };
        }

        return Enumerable.Empty<Skill>();
    }
}

