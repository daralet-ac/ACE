using System.Collections.Generic;
using System.Linq;
using ACE.Database;
using ACE.Database.Models.World;
using Serilog;

namespace ACE.Server.Managers;

/// <summary>
/// Lets content be in the world database, and in the code, before players are meant to see it. The rules are in the world
/// database's content_switch table: each names a bool server property, and what a placed object, an encounter or a weenie is
/// while that property is off or on.<para />
/// The properties are read once, when the server starts, so the world never has some landblocks from each side.
/// </summary>
public static class ContentSwitches
{
    private static readonly ILogger _log = Log.ForContext(typeof(ContentSwitches));

    public const string Direlands = "direlands_enabled";

    private static ContentSwitchRules _rules = new ContentSwitchRules([], _ => false);

    /// <summary>
    /// The Direlands expansion was on when the server started: the Direlands are open, and what came with it elsewhere is there
    /// </summary>
    public static bool DirelandsEnabled { get; private set; }

    /// <summary>
    /// Run once, after PropertyManager and before anything is made from the world database
    /// </summary>
    public static void Initialize()
    {
        DirelandsEnabled = PropertyManager.GetBool(Direlands).Item;

        var rows = DatabaseManager.World.GetAllContentSwitches();

        _rules = new ContentSwitchRules(rows, name => PropertyManager.GetBool(name).Item);

        DatabaseManager.World.SetWeenieStandIns(_rules.Weenies);

        _log.Information(
            "[CONTENT] {Switch} is {State}. {Rules} content switch rules, {Active} of them change something now.",
            Direlands,
            DirelandsEnabled ? "on" : "off",
            rows.Count,
            _rules.Count
        );
    }

    public static List<LandblockInstance> Apply(List<LandblockInstance> instances) => _rules.Apply(instances);

    /// <summary>
    /// The weenie an encounter spawns, or 0 for none
    /// </summary>
    public static uint EncounterWeenie(Encounter encounter) => _rules.EncounterWeenie(encounter);
}

/// <summary>
/// The content switch rules that change something, for one setting of the switches
/// </summary>
public class ContentSwitchRules
{
    private readonly Dictionary<uint, uint> _instances = new();
    private readonly Dictionary<(int Landblock, uint Cell), uint> _encounters = new();
    private readonly Dictionary<uint, uint> _weenies = new();

    public ContentSwitchRules(IEnumerable<ContentSwitch> rows, System.Func<string, bool> isOn)
    {
        foreach (var row in rows)
        {
            var weenie = isOn(row.Switch) ? row.OnWeenie : row.OffWeenie;

            if (weenie == null)
            {
                continue;
            }

            switch (row.Kind)
            {
                case "instance":
                    _instances[row.Target] = weenie.Value;
                    break;
                case "encounter":
                    _encounters[(row.Landblock, row.Target)] = weenie.Value;
                    break;
                case "weenie":
                    _weenies[row.Target] = weenie.Value;
                    break;
            }
        }
    }

    public int Count => _instances.Count + _encounters.Count + _weenies.Count;

    public IReadOnlyDictionary<uint, uint> Weenies => _weenies;

    /// <summary>
    /// What to place in a landblock. The list passed in is the world database's cache, so it is never changed.
    /// </summary>
    public List<LandblockInstance> Apply(List<LandblockInstance> instances)
    {
        if (_instances.Count == 0 || !instances.Any(i => _instances.ContainsKey(i.Guid)))
        {
            return instances;
        }

        var result = new List<LandblockInstance>(instances.Count);

        foreach (var instance in instances)
        {
            if (!_instances.TryGetValue(instance.Guid, out var weenie))
            {
                result.Add(instance);
            }
            else if (weenie != 0)
            {
                result.Add(WithWeenie(instance, weenie));
            }
        }

        return result;
    }

    public uint EncounterWeenie(Encounter encounter) =>
        _encounters.TryGetValue((encounter.Landblock, (uint)(256 * encounter.CellX + encounter.CellY)), out var weenie)
            ? weenie
            : encounter.WeenieClassId;

    private static LandblockInstance WithWeenie(LandblockInstance instance, uint weenie) =>
        new()
        {
            Guid = instance.Guid,
            Landblock = instance.Landblock,
            WeenieClassId = weenie,
            ObjCellId = instance.ObjCellId,
            OriginX = instance.OriginX,
            OriginY = instance.OriginY,
            OriginZ = instance.OriginZ,
            AnglesW = instance.AnglesW,
            AnglesX = instance.AnglesX,
            AnglesY = instance.AnglesY,
            AnglesZ = instance.AnglesZ,
            IsLinkChild = instance.IsLinkChild,
            LastModified = instance.LastModified,
            LandblockInstanceLink = instance.LandblockInstanceLink
        };
}
