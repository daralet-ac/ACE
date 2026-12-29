using System;
using System.Linq;
using ACE.Common;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Server.Entity;
using ACE.Server.Entity.Actions;
using ACE.Server.Entity.AdminUi;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.WorldObjects;
using Serilog;

namespace ACE.Server.Managers;

/// <summary>
/// The Muster and the Assault of Olthoi North. The Muster is on while all three camps are Well-supplied. The Assault starts at
/// the top of the hour if all three are Greatly supplied, whoever is online, and costs no supply. Content follows the events:
/// OlthoiMuster, OlthoiAssault, OlthoiAssaultFront + camp, OlthoiAssaultGuards1 to 3, and OlthoiRout. Without
/// the events in the world data, or with olthoi_muster and olthoi_assault turned off, nothing happens. An Assault that is running when the server goes down is lost.
/// </summary>
public static class OlthoiAssaultManager
{
    private static readonly ILogger _log = Log.ForContext(typeof(OlthoiAssaultManager));

    public const string MusterEvent = "OlthoiMuster";
    public const string AssaultEvent = "OlthoiAssault";
    public const string RoutEvent = "OlthoiRout";

    /// <summary>
    /// Stamped on everyone who earned credit in a won Assault
    /// </summary>
    public const string CreditQuest = "OlthoiAssaultCredit";

    /// <summary>
    /// PropertyInt.AssaultSide of a Matron Guard. The fronts are 1 to 3, in the order of AdminUiRegions.OlthoiNorthCamps.
    /// </summary>
    public const int GuardSide = 4;

    private const double TickSeconds = 5;
    private const long Hour = 3600;
    private const long WarningSeconds = 10 * 60;

    // kills come in from the landblock threads
    private static readonly object _lock = new();

    private static OlthoiAssault _assault;
    private static double _nextTick;
    private static double _routEnds;
    private static long _lastHour = -1;
    private static long _warnedHour = -1;

    public static string FrontEvent(string camp) => $"OlthoiAssaultFront{camp}";

    public static string GuardsEvent(int guards) => $"OlthoiAssaultGuards{guards}";

    /// <summary>
    /// Call once per world tick
    /// </summary>
    public static void Tick()
    {
        var now = Time.GetUnixTime();

        if (now < _nextTick)
        {
            return;
        }

        _nextTick = now + TickSeconds;

        if (PropertyManager.GetBool("olthoi_muster").Item)
        {
            SetEvent(MusterEvent, AllCampsAt(AdminUiRegions.WellSuppliedLevel));
        }

        lock (_lock)
        {
            TickCall((long)now);
            TickAssault(now);
        }

        if (_routEnds > 0 && now >= _routEnds)
        {
            _routEnds = 0;
            SetEvent(RoutEvent, false);
            Announce("The hive closes over the surface of Olthoi North again. The rout is over.");
        }
    }

    private static bool AllCampsAt(long level) =>
        AdminUiRegions.OlthoiNorthCamps.All(camp => PropertyManager.GetLong(AdminUiRegions.SupplyProperty(camp)).Item >= level);

    /// <summary>
    /// The warning at ten to the hour, and the call on the hour. The hour the server starts in doesn't count.
    /// </summary>
    private static void TickCall(long now)
    {
        var hour = now / Hour;
        var onTheHour = _lastHour >= 0 && hour != _lastHour;
        _lastHour = hour;

        if (_assault != null || !PropertyManager.GetBool("olthoi_assault").Item || !EventManager.IsEventAvailable(AssaultEvent))
        {
            return;
        }

        if (onTheHour)
        {
            if (AllCampsAt(AdminUiRegions.GreatlySuppliedLevel))
            {
                Start(now);
            }
        }
        else if (Hour - now % Hour <= WarningSeconds && _warnedHour != hour && AllCampsAt(AdminUiRegions.GreatlySuppliedLevel))
        {
            _warnedHour = hour;
            var minutes = (int)Math.Ceiling((Hour - now % Hour) / 60.0);
            Announce(
                $"The camps of Cragstone's Fists are greatly supplied. If they still are in {minutes} minute{(minutes == 1 ? "" : "s")}, the Fists march on Olthoi North."
            );
        }
    }

    private static void Start(double now)
    {
        _assault = new OlthoiAssault(
            new OlthoiAssaultRules(
                (int)Math.Max(1, PropertyManager.GetLong("olthoi_assault_front_kills").Item),
                (int)Math.Max(1, PropertyManager.GetLong("olthoi_assault_kills_per_player").Item),
                PropertyManager.GetLong("olthoi_assault_front_minutes").Item * 60,
                PropertyManager.GetLong("olthoi_assault_guard_minutes").Item * 60,
                PropertyManager.GetLong("olthoi_assault_rout_minutes").Item * 60,
                PropertyManager.GetDouble("olthoi_assault_guard_credit").Item
            ),
            now
        );

        SetEvent(AssaultEvent, true);

        foreach (var camp in AdminUiRegions.OlthoiNorthCamps)
        {
            SetEvent(FrontEvent(camp), true);
        }

        Announce(
            "Cragstone's Fists march on Olthoi North! The fronts lie south of Merewin's camp, north of Jabir's and east of Lai Lin's. Help win them!"
        );
        _log.Information("[OLTHOI ASSAULT] started");
    }

    private static void TickAssault(double now)
    {
        if (_assault == null)
        {
            return;
        }

        for (var front = 0; front < OlthoiAssault.Fronts; front++)
        {
            var camp = AdminUiRegions.OlthoiNorthCamps[front];

            if (_assault.Phase == OlthoiAssaultPhase.Fronts && _assault.IsFrontWon(front) && IsOn(FrontEvent(camp)))
            {
                SetEvent(FrontEvent(camp), false);
                Announce($"The {camp} camp has won its front!");
            }
        }

        if (!_assault.Tick(now))
        {
            return;
        }

        foreach (var camp in AdminUiRegions.OlthoiNorthCamps)
        {
            SetEvent(FrontEvent(camp), false);
        }

        if (_assault.Phase == OlthoiAssaultPhase.Guards)
        {
            SetEvent(GuardsEvent(_assault.Guards), true);
            Announce(
                _assault.Guards == 1
                    ? "Every front is won. A single Matron Guard comes out of the hive to stop the advance!"
                    : $"The fronts are over: {_assault.FrontsWon} won. {_assault.Guards} Matron Guards come out of the hive to stop the advance!"
            );
            return;
        }

        for (var guards = 1; guards <= OlthoiAssault.Fronts; guards++)
        {
            SetEvent(GuardsEvent(guards), false);
        }

        SetEvent(AssaultEvent, false);

        if (_assault.Won)
        {
            var minutes = PropertyManager.GetLong("olthoi_assault_rout_minutes").Item;
            _routEnds = now + minutes * 60;
            SetEvent(RoutEvent, true);
            Announce($"The Matron Guards have fallen! The olthoi are routed across Olthoi North for {minutes} minutes.");
            Reward();
        }
        else
        {
            Announce("The Assault on Olthoi North has failed. Cragstone's Fists fall back to their camps.");
        }

        _log.Information("[OLTHOI ASSAULT] {Result}, {Fronts} fronts won", _assault.Won ? "won" : "lost", _assault.FrontsWon);
        _assault = null;
    }

    /// <summary>
    /// Stamps the quest and casts Might of Cragstone's Fists on everyone who did enough and is still online
    /// </summary>
    private static void Reward()
    {
        var spellId = (uint)PropertyManager.GetLong("olthoi_assault_spell").Item;

        foreach (var guid in _assault.GetCredited(PropertyManager.GetDouble("olthoi_assault_min_credit").Item))
        {
            var player = PlayerManager.GetOnlinePlayer(guid);

            // on the player's own landblock, as this runs on the world's
            player?.EnqueueAction(
                new ActionEventDelegate(() =>
                {
                    player.QuestManager.Stamp(CreditQuest);

                    if (spellId != 0)
                    {
                        player.CreateEnchantment(player, player, null, new Spell(spellId));
                    }
                })
            );
        }
    }

    /// <summary>
    /// A creature died: it counts if it belongs to the Assault (PropertyInt.AssaultSide)
    /// </summary>
    public static void OnKill(Creature creature)
    {
        var side = creature.GetProperty(PropertyInt.AssaultSide) ?? 0;

        if (side <= 0)
        {
            return;
        }

        var damagers = creature
            .DamageHistory.TotalDamage.Values.Select(info => (Player: info.TryGetPlayerOrOwner(), Damage: (double)info.TotalDamage))
            .Where(d => d.Player != null && d.Damage > 0)
            .ToList();
        var total = damagers.Sum(d => d.Damage);
        var shares = damagers.Select(d => (d.Player.Guid.Full, d.Damage / total)).ToList();

        lock (_lock)
        {
            if (side == GuardSide)
            {
                _assault?.OnGuardKill(shares);
            }
            else
            {
                _assault?.OnFrontKill(side - 1, shares);
            }
        }
    }

    /// <summary>
    /// How the Assault is going, for the Daralet Admin plugin
    /// </summary>
    public static AdminUiAssault GetAdminUiReport()
    {
        var now = Time.GetUnixTime();

        lock (_lock)
        {
            return DescribeForAdminUi(_assault, _routEnds, now);
        }
    }

    internal static AdminUiAssault DescribeForAdminUi(OlthoiAssault assault, double routEnds, double now)
    {
        if (assault == null || assault.Phase == OlthoiAssaultPhase.None)
        {
            var rout = Math.Max(0, routEnds - now);
            return new AdminUiAssault(rout > 0 ? "Rout" : "None", (int)rout, [], 0, 0);
        }

        var fronts = AdminUiRegions
            .OlthoiNorthCamps.Select((camp, front) => new AdminUiAssaultFront(
                camp,
                assault.Kills(front),
                assault.KillsNeeded(front),
                assault.Fighters(front),
                assault.IsFrontWon(front)
            ))
            .ToList();

        return new AdminUiAssault(assault.Phase.ToString(), (int)assault.SecondsLeft(now), fronts, assault.Guards, assault.GuardsLeft);
    }

    private static bool IsOn(string name) => EventManager.GetEventStatus(name) == GameEventState.On;

    private static void SetEvent(string name, bool on)
    {
        // only changes it when it has to: starting and stopping writes to the log every time
        if (!EventManager.IsEventAvailable(name) || IsOn(name) == on)
        {
            return;
        }

        if (on)
        {
            EventManager.StartEvent(name, null, null);
        }
        else
        {
            EventManager.StopEvent(name, null, null);
        }
    }

    private static void Announce(string message) =>
        PlayerManager.BroadcastToAll(new GameMessageSystemChat(message, ChatMessageType.WorldBroadcast), message);
}
