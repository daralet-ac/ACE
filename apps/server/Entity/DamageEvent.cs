using System.Collections.Generic;
using ACE.DatLoader.Entity.AnimationHooks;
using ACE.Entity.Enum;
using ACE.Entity.Models;
using ACE.Server.Managers;
using ACE.Server.WorldObjects;
using ACE.Server.WorldObjects.Entity;
using Serilog;

using ACE.Server.TownEvents;
namespace ACE.Server.Entity;

public partial class DamageEvent
{
    private readonly ILogger _log = Log.ForContext<DamageEvent>();
    private List<WorldObject> _armor;
    private Creature _attacker;
    private AttackHeight _attackHeight;
    private AttackHook _attackHook;
    private MotionCommand? _attackMotion;
    private KeyValuePair<CombatBodyPart, PropertiesBodyPart> _attackPart; // body part this monster is attacking with
    private CreatureSkill _attackSkill;
    private AttackType _attackType; // slash / thrust / punch / kick / offhand / multistrike
    private float _baseDamage;
    private BaseDamageMod _baseDamageMod;
    private Creature_BodyPart _creaturePart;
    private float _criticalChance;
    private float _criticalDamageMod;
    private float _criticalDamageRating;
    private float _criticalDamageResistanceRatingMod;
    private bool _criticalDefendedFromAug;
    private float _damageBeforeMitigation;
    private float _damageMitigated;
    private float _damageResistanceRatingBaseMod;
    private WorldObject _damageSource;
    private Creature _defender;
    private uint _effectiveDefenseSkill;
    private DamageModifiers _damageModifiers;
    private float _evasionMod;
    private bool _generalFailure;
    private bool _isCleaveHit;
    private float _armorPenetration;

    /// <summary>
    /// SKILL BONUS - Perception: rolled once per hit, before the critical hit roll (see PerceptionHitBonus)
    /// </summary>
    private PerceptionHitBonus _perceptionBonus = PerceptionHitBonus.None;
    private bool _invulnerable;
    private MitigationModifiers _mitigationModifiers;
    private bool _overpower;
    private bool _pkBattle;
    private float _pkDamageMod;
    private float _pkDamageResistanceMod;
    private Player _playerAttacker;
    private Player _playerDefender;
    private KeyValuePair<CombatBodyPart, PropertiesBodyPart> _propertiesBodyPart;
    private Quadrant _quadrant;
    private float _weaponResistanceMod;

    private bool IgnoreMagicArmor => (Weapon?.IgnoreMagicArmor ?? false) || (_attacker?.IgnoreMagicArmor ?? false); // ignores impen / banes

    private bool IgnoreMagicResist => (Weapon?.IgnoreMagicResist ?? false) || (_attacker?.IgnoreMagicResist ?? false); // ignores life armor / prots

    public bool Blocked { get; private set; }

    /// <summary>
    /// The Sigil Compass of Bastion blocked it, instead of the block roll
    /// </summary>
    public bool BlockedByTrinket { get; private set; }
    public bool Parried { get; private set; }
    public float CriticalDamageBonusFromTrinket { get; private set; }
    public bool CriticalOverridedByTrinket { get; private set; }
    public bool Evaded { get; private set; }
    public bool LifestoneProtection { get; private set; }
    public PartialEvasion PartialEvasion { get; private set; }
    public uint EffectiveAttackSkill { get; private set; }
    public float SneakAttackMod => _damageModifiers.SneakAttack;
    public bool IsCritical { get; private set; }
    public BodyPart BodyPart { get; private set; }
    public float ShieldMod => _mitigationModifiers.Shield;
    public float Damage { get; private set; }
    public CombatType CombatType { get; private set; }
    public DamageType DamageType { get; private set; }
    public WorldObject Weapon { get; private set; }
    public WorldObject DefenderWeapon { get; private set; }
    public WorldObject Offhand { get; private set; }
    public bool HasDamage => !Evaded && !Blocked && !Parried && !LifestoneProtection;

    public AttackConditions AttackConditions
    {
        get
        {
            var attackConditions = new AttackConditions();

            if (_criticalDefendedFromAug)
            {
                attackConditions |= AttackConditions.CriticalProtectionAugmentation;
            }

            if (_damageModifiers.Recklessness > 1.0f)
            {
                attackConditions |= AttackConditions.Recklessness;
            }

            if (SneakAttackMod > 1.0f)
            {
                attackConditions |= AttackConditions.SneakAttack;
            }

            if (_overpower)
            {
                attackConditions |= AttackConditions.Overpower;
            }

            return attackConditions;
        }
    }

    /// <summary>
    /// Sigil Compass of Might: turns an attack that wasn't going to be a critical hit into one
    /// </summary>
    public void ForceCriticalFromTrinket()
    {
        CriticalOverridedByTrinket = true;
    }

    /// <summary>
    /// Sigil Goggles of Treachery: adds to a critical hit's damage multiplier (1.0 adds +100%)
    /// </summary>
    public void AddTrinketCriticalDamageBonus(float bonus)
    {
        CriticalDamageBonusFromTrinket += bonus;
    }

    /// <summary>
    /// Sigil Pocket Watch of Evasion: a full hit becomes a glancing blow, and a glancing blow a full evade
    /// </summary>
    public void ImproveEvasionFromTrinket()
    {
        if (PartialEvasion == PartialEvasion.None)
        {
            PartialEvasion = PartialEvasion.Some;
            _evasionMod = DamageFormulas.GlancingBlowMod;
            return;
        }

        PartialEvasion = PartialEvasion.All;
        Evaded = true;
        _evasionMod = 1.0f;
    }

    public static DamageEvent CalculateDamage(
        Creature attacker,
        Creature defender,
        WorldObject damageSource,
        MotionCommand? attackMotion = null,
        AttackHook attackHook = null,
        bool cleaveHits = false
    )
    {
        var damageEvent = new DamageEvent { _attackMotion = attackMotion, _attackHook = attackHook };

        damageSource ??= attacker;

        damageEvent.DoCalculateDamage(attacker, defender, damageSource, cleaveHits);

        damageEvent.HandleLogging(attacker, defender);

        // the town event combat log: raiders against the players, guards and Captain, and back
        TownEventManager.OnSwing(
            attacker,
            defender,
            damageEvent.Evaded,
            damageEvent.Blocked,
            damageEvent.Parried,
            damageEvent._damageBeforeMitigation,
            damageEvent.Damage
        );

        // a town event attacker's hits on a player, before mitigation: what a tank takes on for the others
        if (defender is Player playerDefender && damageEvent.HasDamage && !damageEvent.Blocked && !damageEvent.Parried)
        {
            TownEventManager.OnPlayerHit(playerDefender, attacker, damageEvent._damageBeforeMitigation);
        }

        return damageEvent;
    }

    /// <summary>
    /// Runs the attack through its phases: setup, defense (invulnerability, evade, block, parry), damage, mitigation and
    /// effects. The order matters beyond the data each phase needs: many steps roll random numbers or change game state
    /// as they go, so moving one changes which rolls it gets or what the next step sees. In order:
    /// <list type="bullet">
    /// <item>On-attack effects build adrenaline, even if the attack then misses.</item>
    /// <item>Lifestone protection notifies the defender.</item>
    /// <item>Evade: Overpower, the Sigil Puzzle Box of Pursuit, Evasive Stance, the evade roll and the evade-type roll, then
    /// the Sigil Goggles of Precision (which can turn a glancing blow into a full hit) and the Sigil Pocket Watch of Evasion
    /// (which can turn a glancing blow into a full evade). Block and parry each roll after it.</item>
    /// <item>The defender's Sigil Trinkets that trigger on being attacked, evading, blocking or parrying.</item>
    /// <item>A blocked attack triggers Thorns, which rolls its own damage.</item>
    /// <item>Damage: the base damage roll, then the damage modifiers, which roll for a sneak attack and use up Backstab
    /// and the stealth attack flag. The critical hit check uses up the attacker's Reprisal stamp, then rolls the critical
    /// hit, the defender's critical defense augmentation and Perception, the Sigil Compass of Might (which can force the
    /// critical hit) and the Sigil Goggles of Treachery (critical damage), and then the defender's Reprisal.</item>
    /// <item>Mitigation rolls the body part that's hit.</item>
    /// <item>On-hit effects see the hit's damage, including on a late evade (Reprisal, or no body part to hit), which then
    /// sets the damage to 0.</item>
    /// </list>
    /// </summary>
    private void DoCalculateDamage(
        Creature attacker,
        Creature defender,
        WorldObject damageSource,
        bool cleaveHits = false
    )
    {
        if (PropertyManager.GetBool("debug_level_scaling_system").Item && (attacker is Player || defender is Player))
        {
            _log.Information("---- LEVEL SCALING - {Attacker} vs {Defender} ----", attacker.Name, defender.Name);
        }

        if (defender.Name is "Placeholder")
        {
            return;
        }

        // Setup
        _isCleaveHit = cleaveHits;
        SetCombatSources(attacker, defender, damageSource);
        ApplyOnAttackEffects(cleaveHits);

        // Defense
        SetInvulnerable();

        if (_invulnerable)
        {
            return;
        }

        // Evade, block and parry all compare against these skills, so they must be set before any of them roll,
        // including when a guaranteed hit (Overpower, Enrage, Backstab) skips the evade roll.
        SetAttackAndDefenseSkills();

        SetEvaded();
        SetBlocked();
        SetParry();

        if (Blocked)
        {
            CheckForRatingThorns();
        }

        if (_attacker != _defender)
        {
            _playerDefender?.CheckForSigilTrinketsOnDefense(this);
        }

        if (Evaded || Blocked || Parried)
        {
            return;
        }

        // Damage
        _damageBeforeMitigation = GetDamageBeforeMitigation();

        if (_generalFailure)
        {
            return;
        }

        if (_playerAttacker != null && !_isCleaveHit)
        {
            _damageBeforeMitigation *= _playerAttacker.GetLongshotDamageMod(this, _defender);
        }

        // Mitigation
        var mitigation = GetMitigation();
        var cleaveMod = GetCleaveDamageMod(cleaveHits);

        Damage = _damageBeforeMitigation * mitigation * cleaveMod;

        if (_defender.Invulnerable)
        {
            Damage = 0.0f;
            _defender.OnInvulnerableHit();
        }

        // Reprisal or a missing body part may have evaded it by now
        if (_playerDefender != null && _attacker != _defender && !Evaded)
        {
            Damage *= _playerDefender.GetBracingDamageMod(Damage);
        }

        _damageMitigated = _damageBeforeMitigation - Damage;

        // Effects
        ApplyOnHitEffects();

        // Reprisal (during the critical hit) and a missing body part (during the armor lookup) can evade the attack after
        // its damage is rolled. The on-hit effects above still trigger, but no damage is dealt and no threat is generated.
        if (Evaded)
        {
            Damage = 0.0f;
            IsCritical = false;
        }
        else if (_playerDefender != null && _attacker != _defender && Damage > 0.0f)
        {
            _playerDefender.CheckForSigilTrinketsOnDamaged(_attacker, DamageType);
        }
    }

    /// <summary>
    /// The damage multiplier for a cleave hit: a melee cleave onto a nearby target, or a COMBAT ABILITY - Multishot bonus
    /// projectile that found no other enemy and fell back on the main target (Player.LaunchBonusProjectiles)
    /// </summary>
    private float GetCleaveDamageMod(bool cleaveHits)
    {
        if (!cleaveHits)
        {
            return 1.0f;
        }

        return _damageSource is { ProjectileIsCleave: true }
            ? DamageFormulas.MultishotFallbackDamageMod
            : DamageFormulas.CleaveDamageMod;
    }

    /// <summary>
    /// Sets PlayerAttacker, PlayerDefender, Attacker, Defender, PkBattle, AttackSkill, CombatType, DamageSource, Weapon, AttackType, AttackHeight
    /// </summary>
    private void SetCombatSources(Creature attacker, Creature defender, WorldObject damageSource)
    {
        _playerAttacker = attacker as Player;
        _playerDefender = defender as Player;

        _pkBattle = _playerAttacker != null && _playerDefender != null;

        _attacker = attacker;
        _defender = defender;

        _attackSkill = attacker.GetCreatureSkill(attacker.GetCurrentWeaponSkill());

        CombatType = damageSource.ProjectileSource == null ? CombatType.Melee : CombatType.Missile;

        _damageSource = damageSource;

        Weapon =
            damageSource.ProjectileSource == null
                ? attacker.GetEquippedMeleeWeapon()
                : (damageSource.ProjectileLauncher ?? damageSource.ProjectileAmmo);

        DefenderWeapon = defender.GetEquippedWeapon();

        Offhand = attacker.GetEquippedOffHand();

        _attackType = attacker.AttackType;
        _attackHeight = attacker.AttackHeight ?? AttackHeight.Medium;
    }

    /// <summary>
    /// Returns true if the player's equipped weapon uses weaponSkill and the skill that specializes it is specialized
    /// </summary>
    private static bool IsWeaponSkillSpecialized(Player player, Skill weaponSkill)
    {
        var specializationSkill = GetSpecializationSkill(weaponSkill);

        return specializationSkill != null
            && player.GetEquippedWeapon().WeaponSkill == weaponSkill
            && IsSkillSpecialized(player, specializationSkill.Value);
    }

    private static bool IsSkillSpecialized(Player player, Skill creatureSkill)
    {
        return player?.GetCreatureSkill(creatureSkill).AdvancementClass == SkillAdvancementClass.Specialized;
    }

    /// <summary>
    /// Returns true if the player has specialized the skill for a weapon (Unarmed Combat with no weapon)
    /// </summary>
    private static bool IsWeaponSpecialized(Player player, WorldObject weapon)
    {
        if (player == null)
        {
            return false;
        }

        var specializationSkill = GetSpecializationSkill(weapon?.WeaponSkill ?? Skill.UnarmedCombat);

        return specializationSkill != null && IsSkillSpecialized(player, specializationSkill.Value);
    }

    /// <summary>
    /// Returns the skill that has to be specialized for a weapon skill's specialization bonuses, or null if it has none
    /// </summary>
    private static Skill? GetSpecializationSkill(Skill weaponSkill)
    {
        return weaponSkill switch
        {
            Skill.Axe or Skill.Mace or Skill.Sword or Skill.Spear => Skill.MartialWeapons,
            Skill.Crossbow => Skill.Bow,
            Skill.Dagger or Skill.Staff or Skill.UnarmedCombat or Skill.Bow or Skill.ThrownWeapon => weaponSkill,
            _ => null,
        };
    }
}
