using System;
using System.Linq;
using System.Threading;
using ACE.Common;
using ACE.Entity.Enum;
using ACE.Server.Entity.AdminUi;
using ACE.Server.Managers;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.TownEvents;

namespace ACE.Server.Entity;

/// <summary>
/// The Firestorm of Mount Esper. Kills in the cold, held fires and won encounters add up, the way unrest does around a town.
/// Once the points pass a threshold rolled for each Firestorm, the mountain may wake: its fourteen fires light by themselves,
/// the Gelidites come to put them out, and then the Firestorm rises on the highest peak. The more fires were held, the more
/// health it has and the more it leaves. From the start on, no points count until the cooldown is over.
/// </summary>
public static class EsperFirestorm
{
    /// <summary>
    /// On from the first fire to the Firestorm's end
    /// </summary>
    public const string ThawEvent = "EsperThaw";

    /// <summary>
    /// On while the Gelidites come for the fires: players choose which to hold
    /// </summary>
    public const string DefenceEvent = "EsperThawDefence";

    /// <summary>
    /// How many fires were held this time. Each one adds one.
    /// </summary>
    public const string HeldProperty = "esper_thaw_held";

    /// <summary>
    /// How strong the last Firestorm rose, 1 to 3. The crater pays by it
    /// </summary>
    public const string StrengthProperty = "esper_firestorm_strength";

    /// <summary>
    /// Held fires that make the Firestorm greatest, and middling
    /// </summary>
    public const int HeldForGreatest = 8;
    public const int HeldForMiddling = 4;

    /// <summary>
    /// The points so far. Content adds to them with AdjustServerPropertyLong, which comes here and not to the property itself
    /// </summary>
    public const string PointsProperty = "esper_firestorm_points";

    /// <summary>
    /// What stands for GetState in the text of an emote
    /// </summary>
    public const string StateToken = "%esperfirestorm";

    private const string RollProperty = "esper_firestorm_roll";
    private const string RestsUntilProperty = "esper_firestorm_rests_until";
    private const string Place = "on the highest peak of Mount Esper, at 73.5N, 3.2W";

    private const double KillPoints = 1;
    private const double DecayPerMinute = 0.25;
    private const double MaxRoll = 2;
    private const double TickSeconds = 5;
    private const double CheckSeconds = 60;

    // hundredths of a point from any thread, counted at the next tick
    private static long _pending;

    private static double _nextTick;
    private static double _nextCheck;
    private static double _risesAt;
    private static double _endsAt;
    private static bool _toldClose;

    /// <summary>
    /// On while a Firestorm of this strength stands
    /// </summary>
    public static string StrengthEvent(int strength) => $"EsperFirestorm{strength}";

    public static int GetStrength(long held) =>
        held >= HeldForGreatest ? 3
        : held >= HeldForMiddling ? 2
        : 1;

    /// <summary>
    /// A player killed a creature that lives in the cold. Called from any thread
    /// </summary>
    public static void OnKill() => AddPoints(KillPoints);

    /// <summary>
    /// Called from any thread
    /// </summary>
    public static void AddPoints(double points)
    {
        if (points > 0)
        {
            Interlocked.Add(ref _pending, (long)(points * 100));
        }
    }

    /// <summary>
    /// Call once per world tick
    /// </summary>
    public static void Tick(double now)
    {
        if (now < _nextTick)
        {
            return;
        }

        _nextTick = now + TickSeconds;

        var added = Interlocked.Exchange(ref _pending, 0) / 100.0;

        if (!EventManager.IsEventAvailable(ThawEvent))
        {
            return;
        }

        if (_risesAt > 0)
        {
            var held = PropertyManager.GetLong(HeldProperty).Item;

            if (now >= _risesAt || held >= EsperMountains.FireCount)
            {
                Rise(now, held);
            }

            return;
        }

        if (EsperMountains.IsOn(ThawEvent))
        {
            // one left on by a restart is lost, and the mountain rests on
            if (now >= _endsAt)
            {
                var stood = _endsAt > 0;
                End();

                if (stood)
                {
                    EsperMountains.Tell("The Firestorm sinks back into the mountain, and the ice closes over it.");
                }
            }

            return;
        }

        if (!PropertyManager.GetBool("esper_firestorm").Item)
        {
            return;
        }

        var points = GetRest((long)now) > 0 ? 0 : PropertyManager.GetDouble(PointsProperty).Item + added;
        var threshold = GetThreshold();
        var close = points >= threshold;

        if (close && !_toldClose)
        {
            EsperMountains.Tell("The rock is warm underfoot. Mount Esper is close to waking.");
        }

        // points that hover around the threshold don't repeat it
        _toldClose = close || (_toldClose && points >= threshold * 0.9);

        if (now >= _nextCheck)
        {
            _nextCheck = now + CheckSeconds;

            var chance = TownEventManager.GetTriggerChance(points, threshold);

            if (chance > 0 && PlayerManager.GetAllOnline().Any(p => p.IsOnEsper()) && ThreadSafeRandom.Next(0.0f, 1.0f) < chance)
            {
                Wake(now);
                return;
            }

            points = Math.Max(0, points - DecayPerMinute * CheckSeconds / 60);
        }

        SetPoints(points);
    }

    /// <summary>
    /// The Firestorm is dead: content warmed the mountain
    /// </summary>
    public static void OnMountainWarmed()
    {
        // not while the fires are being held, which would skip the Firestorm
        if (_risesAt <= 0 && EsperMountains.IsOn(ThawEvent))
        {
            End();
        }
    }

    private static void Wake(double now)
    {
        var minutes = Math.Max(1, PropertyManager.GetLong("esper_firestorm_defence_minutes").Item);

        _risesAt = now + minutes * 60;
        SetPoints(0);
        PropertyManager.ModifyDouble(RollProperty, 0);
        PropertyManager.ModifyLong(HeldProperty, 0);
        PropertyManager.ModifyLong(
            RestsUntilProperty,
            (long)(now + Math.Max(0, PropertyManager.GetDouble("esper_firestorm_cooldown_hours").Item) * 3600)
        );

        // every fire lasts to the end, unless the Gelidites put it out
        EsperMountains.LightFires(minutes + PropertyManager.GetLong("esper_firestorm_minutes").Item);
        EsperMountains.SetEvent(ThawEvent, true);
        EsperMountains.SetEvent(DefenceEvent, true);

        var message =
            $"Mount Esper is waking! Heat climbs through the rock, and all fourteen fires on its slopes have caught from it. The Gelidites are coming to put them out. The more of them are held, the greater the Firestorm that rises in {minutes} {(minutes == 1 ? "minute" : "minutes")}.";
        PlayerManager.BroadcastToAll(new GameMessageSystemChat(message, ChatMessageType.WorldBroadcast), message);
    }

    private static void Rise(double now, long held)
    {
        var strength = GetStrength(held);

        _risesAt = 0;
        _endsAt = now + PropertyManager.GetLong("esper_firestorm_minutes").Item * 60;
        PropertyManager.ModifyLong(StrengthProperty, strength);
        EsperMountains.SetEvent(DefenceEvent, false);
        EsperMountains.SetEvent(StrengthEvent(strength), true);
        EsperMountains.Tell(DescribeRise(held));
    }

    public static string DescribeRise(long held)
    {
        var fires = held == 1 ? "One fire was held" : $"{held} fires were held";

        return GetStrength(held) switch
        {
            3 => $"{fires}, and the mountain has drunk deep of their heat. A great Firestorm rises {Place}!",
            2 => $"{fires}, and their heat has reached the heart of the mountain. A Firestorm rises {Place}!",
            _ when held > 0 => $"{fires}. The mountain wakes hungry, and a lesser Firestorm rises {Place}!",
            _ => $"No fire was held. The mountain wakes hungry, and a lesser Firestorm rises {Place}!",
        };
    }

    private static void End()
    {
        _endsAt = 0;
        EsperMountains.SetEvent(ThawEvent, false);
        EsperMountains.SetEvent(DefenceEvent, false);

        for (var strength = 1; strength <= 3; strength++)
        {
            EsperMountains.SetEvent(StrengthEvent(strength), false);
        }
    }

    private static void SetPoints(double points)
    {
        if (points != PropertyManager.GetDouble(PointsProperty).Item)
        {
            PropertyManager.ModifyDouble(PointsProperty, points);
        }
    }

    /// <summary>
    /// The points it takes: rolled once for each Firestorm as a multiple of the base, so changing the base counts at once
    /// </summary>
    private static double GetThreshold()
    {
        var roll = PropertyManager.GetDouble(RollProperty).Item;

        if (roll < 1)
        {
            roll = ThreadSafeRandom.Next(1.0f, (float)MaxRoll);
            PropertyManager.ModifyDouble(RollProperty, roll);
        }

        return Math.Max(1, PropertyManager.GetDouble("esper_firestorm_threshold").Item) * roll;
    }

    /// <summary>
    /// Seconds until points count again: after the last Firestorm, and while the mountain is warm
    /// </summary>
    private static long GetRest(long now)
    {
        var rests = PropertyManager.GetLong(RestsUntilProperty).Item - now;
        var warm = PropertyManager.GetLong(EsperMountains.ThawedProperty).Item * 60;

        return Math.Max(0, Math.Max(rests, warm));
    }

    /// <summary>
    /// Whether the fires are being held or the Firestorm stands, for the Daralet Admin plugin
    /// </summary>
    public static AdminUiFirestorm GetAdminUiReport() =>
        DescribeForAdminUi(
            _risesAt,
            EsperMountains.IsOn(ThawEvent) ? _endsAt : 0,
            Time.GetUnixTime(),
            PropertyManager.GetLong(HeldProperty).Item
        );

    /// <param name="risesAt">When the Firestorm rises, 0 if the fires aren't being held</param>
    /// <param name="endsAt">When it sinks back, 0 if it isn't up</param>
    internal static AdminUiFirestorm DescribeForAdminUi(double risesAt, double endsAt, double now, long held)
    {
        if (risesAt > 0)
        {
            return new AdminUiFirestorm("Defence", (int)Math.Max(0, risesAt - now), held, EsperMountains.FireCount, GetStrength(held));
        }

        return endsAt > 0
            ? new AdminUiFirestorm("Firestorm", (int)Math.Max(0, endsAt - now), held, EsperMountains.FireCount, GetStrength(held))
            : new AdminUiFirestorm("None", 0, 0, EsperMountains.FireCount, 0);
    }

    /// <summary>
    /// Tells a player how near the mountain is to waking
    /// </summary>
    public static string GetState()
    {
        var up = EsperMountains.IsOn(ThawEvent);

        if (!up && (!PropertyManager.GetBool("esper_firestorm").Item || !EventManager.IsEventAvailable(ThawEvent)))
        {
            return "The mountain sleeps.";
        }

        return Describe(up, GetRest((long)Time.GetUnixTime()), PropertyManager.GetDouble(PointsProperty).Item / GetThreshold());
    }

    /// <param name="up">The fires are being held, or the Firestorm stands</param>
    /// <param name="restSeconds">Seconds until points count again</param>
    /// <param name="progress">The share of the threshold reached</param>
    public static string Describe(bool up, long restSeconds, double progress)
    {
        if (up)
        {
            return $"The mountain is awake. The Firestorm rises {Place}.";
        }

        if (restSeconds > 0)
        {
            var minutes = (restSeconds + 59) / 60;
            var left = minutes <= 60 ? $"{(minutes + 9) / 10 * 10} minutes" : $"{(minutes + 59) / 60} hours";

            return $"The mountain is spent. Nothing will stir it for a while yet, but less than {left}.";
        }

        return progress switch
        {
            >= 1 => "The mountain is close to waking. The Firestorm could rise at any moment.",
            >= 0.5 => "The mountain is stirring. The more you fight up there, the sooner it wakes.",
            _ => "The mountain is quiet. Fighting up there is what wakes it.",
        };
    }
}
