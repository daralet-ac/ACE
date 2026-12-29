using System.Collections.Generic;
using System.Linq;
using ACE.Common;
using ACE.Database;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity.Actions;
using ACE.Server.Factories;
using ACE.Server.Managers;
using ACE.Server.Network.Structure;
using ACE.Server.Physics.Common;
using Position = ACE.Entity.Position;

namespace ACE.Server.WorldObjects;

/// <summary>
/// Watchers: creatures that never wake, move or fight, and only run their emotes
/// </summary>
partial class Creature
{
    public bool IsWatcher => GetProperty(PropertyBool.IsWatcher) ?? false;

    /// <summary>
    /// The WCID players are shown for a watcher
    /// </summary>
    internal uint? WatcherShownWcid { get; private set; }

    /// <summary>
    /// The attributes and vitals players are shown for a watcher
    /// </summary>
    internal CreatureProfile WatcherShownProfile { get; private set; }

    /// <summary>
    /// The players this watcher has already run its emotes on, for an appraisal and for an attack
    /// </summary>
    private HashSet<(uint Player, bool Attacked)> watcherNoted;

    /// <summary>
    /// Runs a watcher's Scream emotes, once for each player
    /// </summary>
    internal void WatcherOnAppraised(Player player)
    {
        if (!IsDead && WatcherNote(player, false))
        {
            EmoteManager.OnWakeUp(player);
        }
    }

    /// <summary>
    /// Runs a watcher's WoundedTaunt emotes, once for each player, whether or not the attack hit.
    /// An attack that killed it has run its Death emotes instead.
    /// </summary>
    internal void WatcherOnAttacked(Player player)
    {
        if (!IsDead && WatcherNote(player, true))
        {
            EmoteManager.ExecuteEmoteSet(EmoteCategory.WoundedTaunt, null, player);
        }
    }

    /// <summary>
    /// Logs the first time a player appraises or attacks this watcher. Returns FALSE if they already had.
    /// </summary>
    internal bool WatcherNote(Player player, bool attacked)
    {
        watcherNoted ??= new HashSet<(uint Player, bool Attacked)>();

        if (!watcherNoted.Add((player.Guid.Full, attacked)))
        {
            return false;
        }

        _log.Information(
            "[WATCHER] {Player} (0x{PlayerGuid}) {WatcherAction} watcher 0x{WatcherGuid} shown as {WatcherName} at {WatcherLocation}, instance {Instance}, from {WatcherDistance:F1}m",
            player.Name,
            player.Guid,
            attacked ? "attacked" : "appraised",
            Guid,
            Name,
            Location?.ToLOCString(),
            InstanceId,
            PhysicsObj == null || player.PhysicsObj == null ? -1.0 : player.GetDistance(this)
        );

        return true;
    }

    /// <summary>
    /// Shows a watcher to players as another creature
    /// </summary>
    internal void WatcherShowAs(Creature creature)
    {
        Name = creature.Name;
        IconId = creature.IconId;
        Level = creature.Level;
        CreatureType = creature.CreatureType;
        WatcherShownWcid = creature.WeenieClassId;
        WatcherShownProfile = new CreatureProfile(creature);
    }

    /// <summary>
    /// Shows a watcher from a generator as one of the creatures that spawn around it
    /// </summary>
    private void WatcherPrepare()
    {
        if (!IsWatcher || WatcherShownWcid != null || Generator == null)
        {
            return;
        }

        // the outermost generator is the one for the area
        var area = Generator;
        while (area.Generator != null)
        {
            area = area.Generator;
        }

        var wcids = new List<uint>();
        AddGeneratedCreatures(area.WeenieClassId, wcids, new HashSet<uint>());

        if (wcids.Count == 0)
        {
            return;
        }

        // made but never placed, so its stats are the ones it would have here
        if (WorldObjectFactory.CreateNewWorldObject(wcids[ThreadSafeRandom.Next(0, wcids.Count - 1)]) is not Creature creature)
        {
            return;
        }

        creature.Location = new Position(Location);
        creature.InstanceId = InstanceId;
        creature.ApplyArchetypeSystem();

        WatcherShowAs(creature);

        creature.Destroy();
    }

    /// <summary>
    /// Collects the monsters a generator can make, including through the generators it makes
    /// </summary>
    private static void AddGeneratedCreatures(uint generatorWcid, List<uint> wcids, HashSet<uint> visited)
    {
        var profiles = DatabaseManager.World.GetCachedWeenie(generatorWcid)?.PropertiesGenerator;

        if (profiles == null)
        {
            return;
        }

        foreach (var wcid in profiles.Select(p => p.WeenieClassId))
        {
            if (!visited.Add(wcid))
            {
                continue;
            }

            var weenie = DatabaseManager.World.GetCachedWeenie(wcid);

            if (weenie == null)
            {
                continue;
            }

            if (CanShowWatcherAs(weenie))
            {
                wcids.Add(wcid);
            }
            else if (weenie.WeenieType == WeenieType.Generic)
            {
                AddGeneratedCreatures(wcid, wcids, visited);
            }
        }
    }

    internal static bool CanShowWatcherAs(Weenie weenie) =>
        weenie.WeenieType == WeenieType.Creature
        && !string.IsNullOrWhiteSpace(weenie.GetProperty(PropertyString.Name))
        && weenie.GetProperty(PropertyBool.UseArchetypeSystem) == true
        && weenie.GetProperty(PropertyBool.Attackable) != false
        && weenie.GetProperty(PropertyBool.Visibility) != true
        && weenie.GetProperty(PropertyBool.IsWatcher) != true;

    /// <summary>
    /// A chance for a watcher to appear near this monster, when a player just woke it
    /// </summary>
    private void TrySpawnWatcher()
    {
        if (AttackTarget is not Player || DeathTreasureType == null || CurrentLandblock == null)
        {
            return;
        }

        var wcid = PropertyManager.GetLong("watcher_wcid").Item;

        if (wcid <= 0 || ThreadSafeRandom.Next(0.0f, 1.0f) >= PropertyManager.GetDouble("watcher_spawn_chance").Item)
        {
            return;
        }

        var watcher = WorldObjectFactory.CreateNewWorldObject((uint)wcid) as Creature;

        // a wrong setting must not fill the world with real monsters
        if (watcher is not { IsWatcher: true })
        {
            watcher?.Destroy();
            return;
        }

        watcher.WatcherShowAs(this);
        watcher.Location = new Position(Location);
        watcher.InstanceId = InstanceId;

        var delay = ThreadSafeRandom.Next(0.0f, (float)System.Math.Max(0, PropertyManager.GetDouble("watcher_spawn_delay").Item));
        var radius = (float)PropertyManager.GetDouble("watcher_spawn_radius").Item;

        // run by the landblock: the monster may be dead by then
        var chain = new ActionChain();
        chain.AddDelaySeconds(delay);
        chain.AddAction(CurrentLandblock, () => watcher.WatcherEnterWorld(radius));
        chain.EnqueueChain();
    }

    /// <summary>
    /// Places a watcher somewhere within the radius of its location, or at it if nowhere else fits
    /// </summary>
    private void WatcherEnterWorld(float radius)
    {
        if (radius > 0)
        {
            var location = new Position(Location);

            ScatterPos = new SetPosition(new Physics.Common.Position(Location), SetPositionFlags.RandomScatter, radius);
            var placed = EnterWorld();
            ScatterPos = null;

            if (placed)
            {
                return;
            }

            Location = location;
        }

        // the spot can be unplaceable (e.g. a landblock seam); don't leak the object
        if (!EnterWorld())
        {
            Destroy();
        }
    }
}
