using ACE.Common;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Server.Entity;
using ACE.Server.Managers;
using ACE.Server.Network.GameEvent.Events;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.Network.Structure;

namespace ACE.Server.WorldObjects;

/// <summary>
/// The Shroud comes by itself where a player needs it (Shrouded regions and zones, dungeons above their level cap, a Town
/// Defense above the town's level), and leaves ShroudSecondsAfterLeaving after they're out
/// </summary>
partial class Player
{
    private const double ShroudCheckSeconds = 1;
    private const double ShroudSecondsAfterLeaving = 10;

    /// <summary>
    /// The resonance zones look at a player on their heartbeat, every 5 seconds
    /// </summary>
    private const double ShroudZoneSeconds = 6;

    private double _nextShroudCheck;
    private double? _shroudLiftsAt;
    private double _inShroudZoneUntil;

    /// <summary>
    /// The player is above the level that may be in the Shrouded regions without it, and doesn't have the Shroud
    /// </summary>
    public bool NeedsShroudInRegions() => IsAboveShroudedRegionLevel && !IsShrouded();

    private bool IsAboveShroudedRegionLevel => (Level ?? 1) > PropertyManager.GetLong("shrouded_region_free_level").Item;

    /// <summary>
    /// The landblock of the dungeon the player was Shrouded to enter. Saved, so the Shroud comes back when they log in there.
    /// </summary>
    private int? ShroudedDungeon
    {
        get => GetProperty(PropertyInt.ShroudedDungeon);
        set
        {
            if (value == null)
            {
                RemoveProperty(PropertyInt.ShroudedDungeon);
            }
            else
            {
                SetProperty(PropertyInt.ShroudedDungeon, value.Value);
            }
        }
    }

    /// <summary>
    /// Shrouds a player who is about to go through a portal that asks for it
    /// </summary>
    /// <param name="landblock">The landblock the portal leads to, e.g. 0x01E3</param>
    public void ShroudForDungeon(ushort landblock)
    {
        ShroudedDungeon = landblock;
        _shroudLiftsAt = null;

        if (!IsShrouded())
        {
            ApplyShroud("The Shroud settles over you, so you fight at the level of this place.");
        }
    }

    /// <summary>
    /// The player is in a resonance zone with an active shroud
    /// </summary>
    public void OnInShroudZone(double currentUnixTime)
    {
        _inShroudZoneUntil = currentUnixTime + ShroudZoneSeconds;

        ShroudTick(currentUnixTime);
    }

    private bool IsInShroudedDungeon =>
        ShroudedDungeon is { } dungeon
        // a capstone dungeon has copies in other landblocks, and some have more than one part
        && (Location.LandblockId.Landblock == dungeon || CurrentLandblock?.IsFellowshipRequired() == true);

    private bool NeedsShroudHere(double currentUnixTime)
    {
        if (IsInShroudedDungeon || currentUnixTime < _inShroudZoneUntil)
        {
            return true;
        }

        if (Fellowship?.TownDefense is { } townDefense && (Level ?? 1) > townDefense.MaxLevel)
        {
            return true;
        }

        return InstanceId == Landblock.PersistentInstance
            && IsAboveShroudedRegionLevel
            && Attackable
            && ShroudedRegions.FindActive(Location) != null;
    }

    /// <summary>
    /// Shrouds the player where they need it, and lifts the Shroud once they've been out for a while
    /// </summary>
    private void AutomaticShroudTick(double currentUnixTime)
    {
        if (currentUnixTime < _nextShroudCheck)
        {
            return;
        }

        _nextShroudCheck = currentUnixTime + ShroudCheckSeconds;

        ShroudTick(currentUnixTime);
    }

    private void ShroudTick(double currentUnixTime)
    {
        if (Teleporting || Location == null || CurrentLandblock == null || IsLoggingOut)
        {
            return;
        }

        if (NeedsShroudHere(currentUnixTime))
        {
            _shroudLiftsAt = null;

            if (!IsShrouded())
            {
                ApplyShroud("The Shroud settles over you, so you fight at the level of this place.");
            }

            return;
        }

        if (!IsShrouded())
        {
            _shroudLiftsAt = null;

            if (ShroudedDungeon != null)
            {
                ShroudedDungeon = null;
            }

            return;
        }

        _shroudLiftsAt ??= currentUnixTime + ShroudSecondsAfterLeaving;

        if (currentUnixTime >= _shroudLiftsAt)
        {
            _shroudLiftsAt = null;
            ShroudedDungeon = null;

            RemoveShroud();
            PlayParticleEffect(PlayScript.DispelCreature, Guid);
            Session.Network.EnqueueSend(
                new GameMessageSystemChat("The Shroud lifts, and your innate strength returns.", ChatMessageType.Broadcast)
            );
        }
    }

    public void ApplyShroud(string message)
    {
        var spell = new Spell((int)SpellId.Shrouded);
        var addResult = EnchantmentManager.Add(spell, null, null, true);
        Session.Network.EnqueueSend(
            new GameEventMagicUpdateEnchantment(
                Session,
                new Enchantment(this, addResult.Enchantment)
            )
        );
        HandleSpellHooks(spell);
        PlayParticleEffect(PlayScript.SkillDownVoid, Guid);
        Fellowship?.OnFellowShroudChanged();
        Session.Network.EnqueueSend(new GameMessageSystemChat(message, ChatMessageType.Broadcast));
    }

    /// <summary>
    /// Also when the player logs out
    /// </summary>
    private void RemoveShroud()
    {
        var enchantment = EnchantmentManager.GetEnchantment((int)SpellId.Shrouded);

        if (enchantment == null)
        {
            return;
        }

        EnchantmentManager.Dispel(enchantment);
        HandleSpellHooks(new Spell((int)SpellId.Shrouded));
        Fellowship?.OnFellowShroudChanged();
    }
}
