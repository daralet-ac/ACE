using System;
using ACE.Common;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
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
    private double _frostbiteBuilt;
    private double _frostbiteNextRefresh;
    private double _lastWarm;

    // out of the warmth for this long before coming back to it is worth a message again
    private const double WarmthMessageSeconds = 30;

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

        if (IsWarm)
        {
            if (currentUnixTime - _lastWarm > WarmthMessageSeconds)
            {
                Session.Network.EnqueueSend(
                    new GameMessageSystemChat(
                        "Warmth reaches you, and the cold lets go. It can't hurt you while you stay close.",
                        ChatMessageType.Broadcast
                    )
                );
            }

            _lastWarm = currentUnixTime;
        }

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
    /// Frostbite builds with time in the cold, faster the higher the player stands, up to a cap. It holds on the mountain, and
    /// fades by its own time once the player leaves. Using a brazier takes it off (a RemoveEnchantment emote).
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
            _frostbiteBuilt = 0;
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

        var tickSeconds = Math.Max(1, PropertyManager.GetDouble("esper_frostbite_tick_seconds").Item);

        // what each part of the tick was worth, so climbing or coming down counts from the moment it happens
        elapsed *= EsperMountains.IsWhiteout ? 2 : 1;
        _frostbiteSeconds += elapsed;
        _frostbiteBuilt += elapsed / tickSeconds * EsperMountains.GetFrostbiteRate(_coldHeight);

        if (_frostbiteSeconds < tickSeconds)
        {
            return;
        }

        _frostbiteSeconds -= tickSeconds;

        // the small amount keeps sums like 0.1 + 0.2 from falling just short of a whole stack
        var built = (uint)(_frostbiteBuilt + 1e-6);
        _frostbiteBuilt = Math.Max(0, _frostbiteBuilt - built);

        AddFrostbite(built);
    }

    private void AddFrostbite(uint count)
    {
        var max = (uint)Math.Max(0, PropertyManager.GetLong("esper_frostbite_max_stacks").Item);
        var before = GetFrostbiteStacks();

        if (count == 0 || before >= max)
        {
            return;
        }

        var spell = new Spell(FrostbiteSpellId);

        if (spell.NotFound)
        {
            return;
        }

        PropertiesEnchantmentRegistry enchantment = null;

        for (var i = before; i < Math.Min(max, before + count); i++)
        {
            enchantment = EnchantmentManager.Add(spell, this, null).Enchantment;

            if (enchantment == null)
            {
                return;
            }
        }

        Session.Network.EnqueueSend(new GameEventMagicUpdateEnchantment(Session, new Enchantment(this, enchantment)));

        var stacks = GetFrostbiteStacks();

        // a word at the first stack, at every fifth and at the cap, not at every tick
        if (before > 0 && stacks / 5 == before / 5 && stacks < max)
        {
            return;
        }

        HandleSpellHooks(spell);

        var discovery = Math.Round(stacks * PropertyManager.GetDouble("esper_frostbite_discovery").Item * 100);
        var cold = Math.Round(stacks * (spell.StatModVal - 1) * 100);
        var end = stacks >= max ? " It can go no deeper." : "";

        Session.Network.EnqueueSend(
            new GameMessageSystemChat(
                $"Frostbite sets deeper: +{discovery}% discovery, +{cold}% cold damage taken.{end}",
                ChatMessageType.Magic
            )
        );
    }

    /// <summary>
    /// The XP bonus of the player's Frostbite, while they stand in the mountain's cold
    /// </summary>
    private float GetFrostbiteXpBonus() =>
        IsOnEsper() && GetPaidHeight() > EsperMountains.ColdHeight
            ? 1.0f + (float)(GetFrostbiteStacks() * PropertyManager.GetDouble("esper_frostbite_discovery").Item)
            : 1.0f;
}
