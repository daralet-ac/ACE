using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Common;
using ACE.Entity.Enum;
using ACE.Server.Managers;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.WorldObjects;

namespace ACE.Server.Entity;

/// <summary>
/// The Esper Mountains' own rules: damage pays by how high the player stood, warmth keeps the cold off, Frostbite builds up,
/// the braziers' clocks, and the Whiteout storm. Each is off until its server property is set.
/// </summary>
public static class EsperMountains
{
    /// <summary>
    /// The height the cold and the height bonus start at. A player in warmth, indoors or away from snow counts as standing here.
    /// </summary>
    public const float ColdHeight = 200f;

    public const int FireCount = 14;

    /// <summary>
    /// What every ice creature drops, for the Gelidite Vendor
    /// </summary>
    public const uint GeliditeRelicWcid = 2037001;

    public const string WhiteoutEvent = "EsperWhiteout";

    /// <summary>
    /// The mountain is warm for a while: half the cold, and every fire burns by itself. On while esper_thawed_minutes lasts
    /// </summary>
    public const string ThawedEvent = "EsperThawed";

    /// <summary>
    /// The minutes the mountain stays warm. Content sets it, such as the end of the Frore raid
    /// </summary>
    public const string ThawedProperty = "esper_thawed_minutes";

    /// <summary>
    /// The Thaw is going on: no fire burns down, and the Gelidites come for them
    /// </summary>
    public const string ThawEvent = "EsperThaw";

    /// <summary>
    /// The first part of the Thaw, while the fires can be held
    /// </summary>
    public const string ThawDefenceEvent = "EsperThawDefence";

    /// <summary>
    /// How many fires were held in this Thaw. Each brazier adds one.
    /// </summary>
    public const string ThawHeldProperty = "esper_thaw_held";

    /// <summary>
    /// When the storm that blows began, or when the next one will, in unix time
    /// </summary>
    private const string WhiteoutAtProperty = "esper_whiteout_at";

    private const double FireTickSeconds = 60;
    private const double WhiteoutTickSeconds = 5;
    private const double ThawTickSeconds = 5;
    private const double WhiteoutWarningSeconds = 5 * 60;

    private static readonly string[] _fireProperties = Enumerable.Range(1, FireCount).Select(FireProperty).ToArray();

    private static double _nextFireTick;
    private static double _nextWhiteoutTick;
    private static bool _firesRestored;
    private static bool _thawedByMinutes;
    private static long _warnedWhiteout;
    private static double _nextThawTick;
    private static EsperThaw _thaw;

    public static string FireProperty(int fire) => $"esper_fire_{fire:00}_minutes";

    public static string FireEvent(int fire) => $"EsperFire{fire:00}Lit";

    /// <summary>
    /// On while the Firestorm stands, 1 for the weakest to 3
    /// </summary>
    public static string FirestormEvent(int strength) => $"EsperFirestorm{strength}";

    /// <summary>
    /// The share of a creature's height bonus a hit earns: 0 at the bottom of the cold, 1 at the creature's own height
    /// </summary>
    public static double GetPaidShare(float playerHeight, float creatureHeight)
    {
        if (creatureHeight <= ColdHeight)
        {
            return 0;
        }

        return Math.Clamp((playerHeight - ColdHeight) / (creatureHeight - ColdHeight), 0, 1);
    }

    /// <summary>
    /// The average of what each hit earned, weighted by damage
    /// </summary>
    public static double GetWeightedShare(IEnumerable<(double Damage, double Share)> damagers)
    {
        var list = damagers.Where(d => d.Damage > 0).ToList();
        var total = list.Sum(d => d.Damage);

        return total <= 0 ? 0 : list.Sum(d => d.Damage * d.Share) / total;
    }

    /// <summary>
    /// The stacks of Frostbite each tick adds: one above height 200, two above 300, three above 400 and so on
    /// </summary>
    public static int GetFrostbiteRate(float height) =>
        height <= ColdHeight ? 0 : (int)Math.Ceiling((height - ColdHeight) / 100);

    public static bool IsWhiteout => IsOn(WhiteoutEvent);

    /// <summary>
    /// How much harder or softer the air bites on the mountain now
    /// </summary>
    public static float GetColdMod() => (IsWhiteout ? 1.5f : 1.0f) * (IsOn(ThawedEvent) ? 0.5f : 1.0f);

    private static bool IsOn(string eventName) => EventManager.GetEventStatus(eventName) == GameEventState.On;

    /// <summary>
    /// Call once per world tick
    /// </summary>
    public static void Tick()
    {
        var now = Time.GetUnixTime();

        if (now >= _nextFireTick)
        {
            _nextFireTick = now + FireTickSeconds;
            TickFires();
        }

        if (_firesRestored && now >= _nextThawTick)
        {
            _nextThawTick = now + ThawTickSeconds;
            TickThaw(now);
        }

        if (now >= _nextWhiteoutTick)
        {
            _nextWhiteoutTick = now + WhiteoutTickSeconds;
            TickWhiteout((long)now);
        }
    }

    /// <summary>
    /// Takes a minute off every burning fire. The minutes are saved server properties, so the first tick after a restart only
    /// lights the fires that were burning again. Time the server is down doesn't count. While the mountain is warm every fire
    /// burns, and none uses up its own minutes.
    /// </summary>
    private static void TickFires()
    {
        var thawed = PropertyManager.GetLong(ThawedProperty).Item;

        if (thawed > 0 && _firesRestored)
        {
            PropertyManager.ModifyLong(ThawedProperty, --thawed);
        }

        // content or an admin may run the event by hand, so only the end of the minutes stops it
        if (thawed > 0 || _thawedByMinutes)
        {
            SetThawed(thawed > 0);
        }

        var burnsDown = _firesRestored && !IsOn(ThawEvent) && !IsOn(ThawedEvent);
        _firesRestored = true;

        for (var fire = 1; fire <= FireCount; fire++)
        {
            var minutes = PropertyManager.GetLong(_fireProperties[fire - 1]).Item;

            if (minutes > 0 && burnsDown)
            {
                minutes--;
                PropertyManager.ModifyLong(_fireProperties[fire - 1], minutes);
            }

            SetEvent(FireEvent(fire), IsFireLit(minutes, IsOn(ThawedEvent)));
        }
    }

    /// <summary>
    /// A fire burns while it has minutes of its own, or while the whole mountain is warm
    /// </summary>
    public static bool IsFireLit(long minutes, bool thawed) => minutes > 0 || thawed;

    /// <summary>
    /// The Thaw: starts when all the fires burn at once, holds until the Firestorm is dead or its time is up. One that is
    /// running when the server goes down is lost, and the mountain rests as if it had ended.
    /// </summary>
    private static void TickThaw(double now)
    {
        if (_thaw == null)
        {
            // left on by a restart
            if (IsOn(ThawEvent))
            {
                EndThaw();
            }

            if (!PropertyManager.GetBool("esper_thaw").Item || !EventManager.IsEventAvailable(ThawEvent))
            {
                return;
            }

            var fires = _fireProperties.Count(property => PropertyManager.GetLong(property).Item > 0);
            var warm = IsOn(ThawedEvent) || PropertyManager.GetLong(ThawedProperty).Item > 0;

            if (!EsperThaw.CanStart(fires, warm, (long)now, PropertyManager.GetLong("esper_thaw_rests_until").Item))
            {
                return;
            }

            _thaw = new EsperThaw(
                now,
                PropertyManager.GetLong("esper_thaw_defence_minutes").Item * 60,
                PropertyManager.GetLong("esper_thaw_firestorm_minutes").Item * 60
            );
            PropertyManager.ModifyLong(ThawHeldProperty, 0);
            PropertyManager.ModifyLong("esper_thaw_rests_until", (long)now + PropertyManager.GetLong("esper_thaw_rest_hours").Item * 3600);
            SetEvent(ThawEvent, true);
            SetEvent(ThawDefenceEvent, true);
            Tell(
                "All fourteen fires burn, and Mount Esper stirs under the ice! The Gelidites are coming for the heat. Hold what fires you can."
            );
            return;
        }

        var held = PropertyManager.GetLong(ThawHeldProperty).Item;

        if (!_thaw.Tick(now, held))
        {
            return;
        }

        if (_thaw.Phase == EsperThawPhase.Firestorm)
        {
            SetEvent(ThawDefenceEvent, false);
            SetEvent(FirestormEvent(_thaw.Strength), true);
            Tell(
                $"{(held == 1 ? "One fire was" : $"{held} fires were")} held. The mountain opens, and a Firestorm rises on the highest peak of Esper, at 73.5N, 3.2W!"
            );
        }
        else
        {
            EndThaw();
            Tell("The Firestorm sinks back into the mountain, and the ice closes over it.");
        }
    }

    private static void EndThaw()
    {
        _thaw = null;
        SetEvent(ThawEvent, false);
        SetEvent(ThawDefenceEvent, false);

        for (var strength = 1; strength <= 3; strength++)
        {
            SetEvent(FirestormEvent(strength), false);
        }
    }

    private static void SetThawed(bool on)
    {
        _thawedByMinutes = on;

        if (IsOn(ThawedEvent) == on)
        {
            return;
        }

        SetEvent(ThawedEvent, on);

        if (IsOn(ThawedEvent) == on)
        {
            Tell(
                on
                    ? "Heat rolls up out of the mountain. Every fire on Mount Esper is burning."
                    : "The stolen heat is spent. The fires of Mount Esper burn low, and the cold comes back."
            );
        }
    }

    /// <summary>
    /// A server property was set by content: a brazier was lit or put out, or the mountain warmed, so the events follow at once
    /// </summary>
    public static void OnPropertySet(string property)
    {
        if (property == ThawedProperty)
        {
            // the Firestorm's death warms the mountain, which ends the Thaw
            if (_thaw?.Phase == EsperThawPhase.Firestorm && PropertyManager.GetLong(property).Item > 0)
            {
                EndThaw();
            }

            SetThawed(PropertyManager.GetLong(property).Item > 0);

            for (var each = 1; each <= FireCount; each++)
            {
                var minutes = PropertyManager.GetLong(_fireProperties[each - 1]).Item;
                SetEvent(FireEvent(each), IsFireLit(minutes, IsOn(ThawedEvent)));
            }

            return;
        }

        var fire = Array.IndexOf(_fireProperties, property) + 1;

        if (fire > 0)
        {
            SetEvent(FireEvent(fire), IsFireLit(PropertyManager.GetLong(property).Item, IsOn(ThawedEvent)));
        }
    }

    private static void SetEvent(string name, bool on)
    {
        // only changes it when it has to: starting and stopping writes to the log every time
        if (EventManager.IsEventAvailable(name) && IsOn(name) != on)
        {
            if (on)
            {
                EventManager.StartEvent(name, null, null);
            }
            else
            {
                EventManager.StopEvent(name, null, null);
            }
        }
    }

    /// <summary>
    /// The start of the storm that blows now or comes next. Once one is over, the next starts a gap after it began. If that is
    /// past too, as after a long time down, the gap counts from now.
    /// </summary>
    public static long GetWhiteoutStart(long start, long now, long lengthSeconds, long gapSeconds)
    {
        if (start > 0 && now < start + lengthSeconds)
        {
            return start;
        }

        return start > 0 && start + gapSeconds > now ? start + gapSeconds : now + gapSeconds;
    }

    private static void TickWhiteout(long now)
    {
        var minHours = PropertyManager.GetDouble("esper_whiteout_min_hours").Item;
        var maxHours = PropertyManager.GetDouble("esper_whiteout_max_hours").Item;
        var length = PropertyManager.GetLong("esper_whiteout_minutes").Item * 60;

        // content or an admin may run the event by hand while the schedule is off
        if (maxHours <= 0 || length <= 0 || !EventManager.IsEventAvailable(WhiteoutEvent))
        {
            return;
        }

        var gap = (long)(ThreadSafeRandom.Next((float)Math.Clamp(minHours, 0, maxHours), (float)maxHours) * 3600);
        var saved = PropertyManager.GetLong(WhiteoutAtProperty).Item;
        var start = GetWhiteoutStart(saved, now, length, gap);

        if (start != saved)
        {
            PropertyManager.ModifyLong(WhiteoutAtProperty, start);
        }

        var blowing = now >= start;

        if (blowing != IsWhiteout)
        {
            SetEvent(WhiteoutEvent, blowing);
            Tell(blowing ? "The Whiteout is here. The mountain disappears." : "The Whiteout blows itself out.");
        }

        if (!blowing && start - now <= WhiteoutWarningSeconds && _warnedWhiteout != start)
        {
            _warnedWhiteout = start;
            Tell("The wind turns, and the sky goes white in the north. A Whiteout is coming. Find a fire, or go down.");
        }
    }

    /// <summary>
    /// Tells everyone on the mountain
    /// </summary>
    private static void Tell(string message)
    {
        foreach (var player in PlayerManager.GetAllOnline())
        {
            if (player.IsOnEsper())
            {
                player.Session?.Network.EnqueueSend(new GameMessageSystemChat(message, ChatMessageType.WorldBroadcast));
            }
        }
    }
}
