using System;
using ACE.Common;
using ACE.Entity.Enum;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.WorldObjects;

namespace ACE.Server.Entity;

public partial class DamageEvent
{
    /// <summary>
    /// Effects of making an attack, whether or not it hits
    /// </summary>
    private void ApplyOnAttackEffects(bool cleaveHits = false)
    {
        if (cleaveHits)
        {
            return;
        }

        if (Weapon is not null && _playerAttacker is { RelentlessStanceIsActive: true })
        {
            _playerAttacker.IncreaseRelentlessAdrenalineMeter(Weapon);
        }

        if (Weapon is not null && _playerAttacker is { FuryStanceIsActive: true })
        {
            _playerAttacker.IncreaseFuryAdrenalineMeter(Weapon);
        }
    }

    /// <summary>
    /// Effects of an attack that got past evade, block and parry, once its damage is final
    /// </summary>
    private void ApplyOnHitEffects()
    {
        // jewel stamps and procs need the attack to land; the rest also trigger on a late evade (see DoCalculateDamage)
        if (!Evaded)
        {
            CheckForRatingPostDamageEffects();
        }

        CheckForCombatAbilityFuryBuildUpWhenDamaged();
        CheckForCombatAbilityAegisRestoration();
        CheckForWeaponMasterEffects();
        CheckForEnchantedBlade(_playerAttacker, _defender, _attackHeight);

        if (!Evaded && Damage > 0)
        {
            CheckForCraftEffects();
        }
    }

    /// <summary>
    /// The unique crafts that act when a hit lands: Slayer's Edge and Hunter's Wraps attune, Serrated Edge and Barbed
    /// Arrowheads make the target bleed, Spiked Plating reflects melee damage
    /// </summary>
    private void CheckForCraftEffects()
    {
        if (_playerAttacker != null && _defender != null && _defender is not Player)
        {
            WeaponTreatment.OnWeaponDamaged(_playerAttacker, Weapon, _defender);

            var bleedChance = WeaponTreatment.GetBleedChance(Weapon);

            if (CombatType == CombatType.Missile && WeaponTreatment.GetAmmoEffect(_playerAttacker) == AmmoEffect.Barbed)
            {
                bleedChance = Math.Max(bleedChance, WeaponTreatment.CraftBleedChance);
            }

            if (bleedChance > 0 && ThreadSafeRandom.Next(0.0f, 1.0f) < bleedChance)
            {
                _log.Debug("[CRAFTEFFECT] {Player} bleeds {Defender} for {Amount} of a {Damage} hit", _playerAttacker.Name, _defender.Name, Damage * WeaponTreatment.CraftBleedShare, Damage);
                CraftBleed(Damage * WeaponTreatment.CraftBleedShare);
            }
        }

        if (_playerDefender != null && _attacker != null && _attacker is not Player)
        {
            ArmorTreatment.OnWearerDamaged(_playerDefender, _attacker);

            if (CombatType == CombatType.Melee && _playerDefender.GetDistance(_attacker) < 10)
            {
                var pieces = ArmorTreatment.CountWorn(_playerDefender, ArmorTreatmentKind.SpikedPlating);

                if (pieces > 0)
                {
                    var reflected = ApplyReactiveDamage(
                        _playerDefender,
                        _attacker,
                        DamageType,
                        Damage * (float)(ArmorTreatment.SpikedReflectPerPiece * pieces)
                    );

                    _log.Debug("[CRAFTEFFECT] {Player} Spiked Plating x{Pieces} reflects {Reflected} of a {Damage} hit", _playerDefender.Name, pieces, reflected, Damage);

                    if (reflected is > 0)
                    {
                        _playerDefender.Session.Network.EnqueueSend(
                            new GameMessageSystemChat($"Your Spiked Plating deals {reflected} damage back to {_attacker.Name}.", ChatMessageType.CombatSelf)
                        );
                    }
                }
            }
        }
    }

    /// <summary>
    /// A crafted bleed: the Bleeding spell, for this much damage in all over its 20 seconds (4 ticks). Only the target's
    /// bleed and damage over time resistance lower it. Bleeding a target again before the last bleed is done adds what was
    /// left of it to the new one, so no hit's bleed is lost.
    /// </summary>
    private void CraftBleed(float totalDamage)
    {
        var spell = new Spell(SpellId.Bleed);

        if (spell.NotFound || totalDamage <= 0)
        {
            return;
        }

        // the hit has already been through the target's defenses, and each tick goes through its ward, damage resistance
        // rating and level scaling again: raise the bleed by as much as those take off
        var tickMitigation =
            _defender.GetWardMod(_playerAttacker, _defender, WorldObject.GetSpellWardPenetration(_playerAttacker, Weapon, spell))
            * _defender.GetDamageResistRatingMod(CombatType.Magic)
            * LevelScaling.GetMonsterDamageTakenHealthScalar(_playerAttacker, _defender);

        totalDamage /= Math.Max(tickMitigation, 0.1f);

        AddBleed(spell, totalDamage);

        _defender.EnqueueBroadcast(new GameMessageScript(_defender.Guid, PlayScript.DirtyFightingDamageOverTime));

        _playerAttacker.Session.Network.EnqueueSend(
            new GameMessageSystemChat($"You cause {_defender.Name} to bleed!", ChatMessageType.Broadcast)
        );
    }

    /// <summary>
    /// Puts this player's bleed on the target: totalDamage over its ticks, or what the spell itself gives if null. Each
    /// player has one bleed on a target, next to other players' (EnchantmentManager.WithEveryPlayersBleeds). What was left
    /// of this player's last one is added to the new one.
    /// </summary>
    private void AddBleed(Spell spell, float? totalDamage = null)
    {
        var enchantments = _defender.EnchantmentManager;
        var previous = enchantments.GetEnchantment(spell.Id, _playerAttacker.Guid.Full);
        var unspent = 0.0f;

        if (previous != null)
        {
            unspent = previous.StatModValue * GetBleedTicksLeft(previous.Duration, previous.StartTime, _defender.HeartbeatInterval ?? 5.0);
            enchantments.Dispel(previous);
        }

        var bleed = enchantments.Add(spell, _playerAttacker, Weapon).Enchantment;
        var ticks = Math.Max(1, enchantments.GetNumTicks(bleed));

        if (totalDamage != null)
        {
            bleed.StatModValue = totalDamage.Value / ticks;
        }

        bleed.StatModValue += unspent / ticks;
    }

    /// <summary>
    /// The ticks an enchantment has left. StartTime counts down from 0 as it runs.
    /// </summary>
    internal static int GetBleedTicksLeft(double duration, double startTime, double heartbeatInterval)
    {
        return (int)Math.Ceiling(Math.Max(0, duration + startTime) / heartbeatInterval);
    }

    private void CheckForWeaponMasterEffects()
    {
        if (_playerAttacker is not { WeaponMasterSingleUseIsActive: true } || Weapon is null)
        {
            return;
        }

        var powerLevel = _playerAttacker.GetPowerAccuracyBar();

        if (powerLevel < 0.5)
        {
            return;
        }

        var weaponTier = DamageFormulas.GetWeaponMasterTier(Weapon.Tier);

        switch (Weapon.WeaponSkill)
        {
            case Skill.Axe:
            case Skill.Dagger:

                WeaponMasterBleed(powerLevel);

                break;
            case Skill.Mace:
            case Skill.Staff:

                WeaponMasterDaze(weaponTier, powerLevel);

                break;
            case Skill.UnarmedCombat:

                WeaponMasterOffBalance(weaponTier, powerLevel);

                break;
            case Skill.ThrownWeapon:

                if (Weapon.Name.Contains("Dagger") || Weapon.Name.Contains("Axe"))
                {
                    WeaponMasterBleed(powerLevel);
                }
                else if (Weapon.Name.Contains("Club"))
                {
                    WeaponMasterDaze(weaponTier, powerLevel);
                }
                else if (Weapon.Name.Contains("Shouken"))
                {
                    WeaponMasterOffBalance(weaponTier, powerLevel);
                }

                break;
        }
    }

    private static void CheckForEnchantedBlade(Player player, Creature target, AttackHeight attackHeight)
    {
        if (player is null)
        {
            return;
        }

        var spell = attackHeight switch
        {
            AttackHeight.High => player.EnchantedBladeHighStoredSpell,
            AttackHeight.Medium => player.EnchantedBladeMedStoredSpell,
            AttackHeight.Low => player.EnchantedBladeLowStoredSpell,
            _ => null
        };

        if (spell is null)
        {
            return;
        }

        var weapon = player.GetEquippedMeleeWeapon();

        if (weapon is null)
        {
            return;
        }

        var spellCraft = weapon.ItemSpellcraft ?? 1;

        // power bar adds +0% to +100% damage to enchanted blade spells
        var powerBarDamageMultiplier = 1.0 + player.PowerLevel;

        player.TryCastSpell(
            spell,
            target,
            weapon: weapon,
            fromProc: true,
            weaponSpellcraft: spellCraft,
            damageMultiplier: powerBarDamageMultiplier
        );

        player.EnchantedBladeHighStoredSpell = null;
        player.EnchantedBladeMedStoredSpell = null;
        player.EnchantedBladeLowStoredSpell = null;
    }

    private void WeaponMasterOffBalance(int weaponTier, float powerLevel)
    {
        ApplyWeaponMasterDebuff(
            SpellId.Unbalanced,
            PlayScript.DirtyFightingDefenseDebuff,
            $"You put {_defender.Name} off-balance, reducing their defense skill!",
            weaponTier,
            powerLevel
        );
    }

    private void WeaponMasterDaze(int weaponTier, float powerLevel)
    {
        ApplyWeaponMasterDebuff(
            SpellId.Dazed,
            PlayScript.DirtyFightingAttackDebuff,
            $"You daze {_defender.Name}, reducing their attack skill!",
            weaponTier,
            powerLevel
        );
    }

    /// <summary>
    /// Applies a Weapon Master debuff spell to the defender, scaled by power bar and weapon tier, and uses up Weapon Master
    /// </summary>
    private void ApplyWeaponMasterDebuff(
        SpellId spellId,
        PlayScript playScript,
        string message,
        int weaponTier,
        float powerLevel
    )
    {
        var tierMod = DamageFormulas.GetWeaponMasterTierMod(weaponTier);

        var debuffSpell = new Spell(spellId);

        if (debuffSpell.NotFound)
        {
            return;
        }

        debuffSpell.SpellStatModVal *= powerLevel * tierMod;

        _defender.EnchantmentManager.Add(debuffSpell, _playerAttacker, Weapon);

        _defender.EnqueueBroadcast(new GameMessageScript(_defender.Guid, playScript));

        _playerAttacker.Session.Network.EnqueueSend(new GameMessageSystemChat(message, ChatMessageType.Broadcast));

        _playerAttacker.WeaponMasterSingleUseIsActive = false;
    }

    /// <summary>
    /// Triggers a bleed damage DoT on the target.
    /// Base damage of Bleed spell is 500. Damage is reduced depending on weapon damage roll
    /// and power bar level setting.
    /// </summary>
    private void WeaponMasterBleed(float powerLevel)
    {
        if (Weapon.Damage is null)
        {
            return;
        }

        var weaponTypeDamageRange = DamageFormulas.GetBleedWeaponDamageRange(Weapon.WeaponSkill);

        if (weaponTypeDamageRange is null)
        {
            _log.Warning(
                "WeaponMasterBleed({Attacker}, {Weapon}) - no damage range for weapon skill {WeaponSkill}",
                _playerAttacker.Name,
                Weapon.Name,
                Weapon.WeaponSkill
            );
            return;
        }

        var weaponDamageScale = DamageFormulas.GetBleedDamageScale(Weapon.Damage.Value, weaponTypeDamageRange.Value);

        var spell = new Spell(SpellId.Bleed);

        if (spell.NotFound)
        {
            return;
        }

        spell.SpellStatModVal = powerLevel * weaponDamageScale;

        AddBleed(spell);
        _defender.EnqueueBroadcast(new GameMessageScript(_defender.Guid, PlayScript.DirtyFightingDamageOverTime));

        _playerAttacker.Session.Network.EnqueueSend(
            new GameMessageSystemChat($"You cause {_defender.Name} to bleed!", ChatMessageType.Broadcast)
        );

        _playerAttacker.WeaponMasterSingleUseIsActive = false;
    }

    /// <summary>
    /// RATING (jewels) POST-DAMAGE STAMPS / PROCS / BONUSES
    /// </summary>
    private void CheckForRatingPostDamageEffects()
    {
        if (_playerAttacker != null)
        {
            Jewel.HandlePlayerAttackerBonuses(_playerAttacker, _defender, Damage, DamageType);
            Jewel.HandleMeleeMissileAttackerRampingQuestStamps(_playerAttacker, _defender, DamageType);
        }

        if (_playerDefender != null)
        {
            Jewel.HandlePlayerDefenderBonuses(_playerDefender, _attacker, Damage);
            Jewel.HandleMeleeMissileDefenderRampingQuestStamps(_playerDefender, _attacker);
        }
    }

    /// <summary>
    /// COMBAT ABILITY - Fury (build-up).
    /// </summary>
    private void CheckForCombatAbilityFuryBuildUpWhenDamaged()
    {
        if (_playerDefender is { FuryStanceIsActive: true })
        {
            var furyGained = Damage / _playerDefender.Health.MaxValue / 10;
            _playerDefender.AdrenalineMeter += furyGained;

            if (_playerDefender.AdrenalineMeter > 1.0f)
            {
                _playerDefender.AdrenalineMeter = 1.0f;
            }
        }
    }

    /// <summary>
    /// COMBAT ABILITY - Aegis: Restore stamina and mana equal to 10% of the damage prevented by Aegis.
    /// </summary>
    private void CheckForCombatAbilityAegisRestoration()
    {
        // _mitigationModifiers.Aegis is 1.0 unless Aegis reduced this hit
        if (_playerDefender is null || _mitigationModifiers.Aegis is <= 0.0f or >= 1.0f)
        {
            return;
        }

        // Damage already includes the Aegis reduction, so this is the amount Aegis alone prevented
        var damagePrevented = Damage / _mitigationModifiers.Aegis - Damage;
        var restoreAmount = (int)Math.Round(damagePrevented * Player.AegisRestorationMod);

        if (restoreAmount <= 0)
        {
            return;
        }

        _playerDefender.UpdateVitalDelta(_playerDefender.Stamina, restoreAmount);
        _playerDefender.UpdateVitalDelta(_playerDefender.Mana, restoreAmount);
    }
}
