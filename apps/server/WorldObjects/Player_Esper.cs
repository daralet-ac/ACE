using System;
using ACE.Common;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Server.Entity;
using ACE.Server.Managers;
using ACE.Server.Network.GameEvent.Events;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.Network.Structure;
using ACE.Server.Physics.Common;
using Landblock = ACE.Server.Entity.Landblock;

namespace ACE.Server.WorldObjects;

partial class Player
{
    // the heights the last two checks found, so stepping out of the warmth to hit something doesn't pay
    private float _coldHeight = EsperMountains.ColdHeight;
    private float _previousColdHeight = EsperMountains.ColdHeight;

    private double _lastColdCheck;
    private double _frostbiteSeconds;
    private double _frostbiteNextRefresh;
    private bool _killedInTheCold;

    /// <summary>
    /// Something warm is close enough to keep the air from hurting
    /// </summary>
    public bool IsWarm { get; private set; }

    /// <summary>
    /// The player is above the Shroud line of the Esper Mountains, whether or not it asks for the Shroud now
    /// </summary>
    public bool IsOnEsper() =>
        InstanceId == Landblock.PersistentInstance
        && Location != null
        && ShroudedRegions.Esper.Contains(Location.LandblockId.Landblock);

    /// <summary>
    /// The height the player's damage is paid for: the lowest of where they stand and their last two checks, 200 in warmth
    /// </summary>
    public float GetPaidHeight() =>
        Location == null
            ? EsperMountains.ColdHeight
            : Math.Max(
                EsperMountains.ColdHeight,
                Math.Min(Location.PositionZ, Math.Min(_coldHeight, _previousColdHeight))
            );

    /// <summary>
    /// Looks at how cold it is where the player stands. Call on the heartbeat, before CheckFrigidDamage.
    /// </summary>
    private void UpdateColdHeight(double currentUnixTime)
    {
        _previousColdHeight = _coldHeight;

        var inCold = IsInFrigidAir();
        IsWarm = inCold && IsNearWarmth();
        _coldHeight = inCold && !IsWarm ? Location.PositionZ : EsperMountains.ColdHeight;

        TickFrostbite(currentUnixTime);
    }

    /// <summary>
    /// Outdoors, above height 200, on or near snow
    /// </summary>
    private bool IsInFrigidAir()
    {
        if (IsDead || Teleporting || Location == null || PhysicsObj?.Position == null || Location.PositionZ <= EsperMountains.ColdHeight)
        {
            return false;
        }

        // Snow textures only exist on outdoor landcells (cell ID lower 16 bits < 0x100)
        if ((PhysicsObj.Position.ObjCellID & 0xFFFF) >= 0x100)
        {
            return false;
        }

        var landblock = LScape.get_landblock(PhysicsObj.Position.ObjCellID, InstanceId);

        return landblock != null && landblock.NearSnow(PhysicsObj.Position.Frame.Origin, 50f);
    }

    private bool IsNearWarmth()
    {
        foreach (var obj in PhysicsObj.ObjMaint.GetVisibleObjectsValues())
        {
            var source = obj.WeenieObj?.WorldObject;
            var radius = source is null or Creature ? null : source.GetProperty(PropertyFloat.WarmthRadius);

            if (radius > 0 && source.Location != null && Location.SquaredDistanceTo(source.Location) <= radius * radius)
            {
                return true;
            }
        }

        return false;
    }

    private static uint FrostbiteSpellId => (uint)PropertyManager.GetLong("esper_frostbite_spell").Item;

    public uint GetFrostbiteStacks()
    {
        var spellId = FrostbiteSpellId;
        var frostbite = spellId == 0 ? null : EnchantmentManager.GetEnchantment(spellId);

        return frostbite == null ? 0 : frostbite.SpellStacks + 1;
    }

    /// <summary>
    /// The player hurt a creature that died. Frostbite only builds for those who hunt.
    /// </summary>
    public void OnMountainKill(bool inTheCold)
    {
        if (inTheCold && IsOnEsper())
        {
            _killedInTheCold = true;
        }
    }

    /// <summary>
    /// A stack of Frostbite for every few minutes in the cold with a kill in them. It holds on the mountain, and fades by its
    /// own time once the player leaves. Using a brazier takes it off (a RemoveEnchantment emote).
    /// </summary>
    private void TickFrostbite(double currentUnixTime)
    {
        // a long gap means the player was away
        var elapsed = Math.Clamp(currentUnixTime - _lastColdCheck, 0, 15);
        _lastColdCheck = currentUnixTime;

        var spellId = FrostbiteSpellId;

        if (spellId == 0 || !IsOnEsper())
        {
            _frostbiteSeconds = 0;
            _killedInTheCold = false;
            return;
        }

        if (currentUnixTime >= _frostbiteNextRefresh)
        {
            _frostbiteNextRefresh = currentUnixTime + 60;

            var held = EnchantmentManager.GetEnchantment(spellId);

            if (held != null)
            {
                held.StartTime = 0;
                Session.Network.EnqueueSend(new GameEventMagicUpdateEnchantment(Session, new Enchantment(this, held)));
            }
        }

        if (_coldHeight <= EsperMountains.ColdHeight)
        {
            return;
        }

        _frostbiteSeconds += elapsed * (EsperMountains.IsWhiteout ? 2 : 1);

        if (_frostbiteSeconds < PropertyManager.GetDouble("esper_frostbite_seconds").Item)
        {
            return;
        }

        _frostbiteSeconds = 0;

        if (!_killedInTheCold)
        {
            return;
        }

        _killedInTheCold = false;

        var spell = new Spell(spellId);

        if (spell.NotFound)
        {
            return;
        }

        var result = EnchantmentManager.Add(spell, this, null);

        if (result.Enchantment == null)
        {
            return;
        }

        Session.Network.EnqueueSend(new GameEventMagicUpdateEnchantment(Session, new Enchantment(this, result.Enchantment)));
        HandleSpellHooks(spell);

        var stacks = GetFrostbiteStacks();
        var discovery = Math.Round(stacks * PropertyManager.GetDouble("esper_frostbite_discovery_per_stack").Item * 100);

        Session.Network.EnqueueSend(
            new GameMessageSystemChat(
                $"Frostbite sets deeper: {stacks} stack{(stacks == 1 ? "" : "s")}, +{discovery}% discovery.",
                ChatMessageType.Magic
            )
        );
    }

    /// <summary>
    /// The XP bonus of the player's Frostbite, while they stand in the mountain's cold
    /// </summary>
    private float GetFrostbiteXpBonus() =>
        IsOnEsper() && GetPaidHeight() > EsperMountains.ColdHeight
            ? 1.0f + (float)(GetFrostbiteStacks() * PropertyManager.GetDouble("esper_frostbite_discovery_per_stack").Item)
            : 1.0f;
}
