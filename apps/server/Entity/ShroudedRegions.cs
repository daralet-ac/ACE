using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ACE.Entity;
using ACE.Server.Managers;

namespace ACE.Server.Entity;

/// <summary>
/// An outdoor region that Shrouds players above shrouded_region_free_level (Player_Shroud), by landblock instead of by circle
/// like the resonance zones
/// </summary>
public class ShroudedRegion
{
    /// <summary>
    /// What shrouded_regions calls it
    /// </summary>
    public string Key { get; }

    public string Name { get; }

    private readonly HashSet<ushort> _landblocks;

    public ShroudedRegion(
        string key,
        string name,
        IEnumerable<string> landblockRows
    )
    {
        Key = key;
        Name = name;
        _landblocks = landblockRows.SelectMany(ParseRow).ToHashSet();
    }

    public int Count => _landblocks.Count;

    /// <param name="landblock">The landblock's X and Y, e.g. 0x72CC</param>
    public bool Contains(ushort landblock) => _landblocks.Contains(landblock);

    /// <summary>
    /// The landblocks of a row such as "72: C5-CC D0"
    /// </summary>
    public static IEnumerable<ushort> ParseRow(string row)
    {
        var parts = row.Split(':');
        var x = Hex(parts[0]);

        foreach (var range in parts[1].Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var ends = range.Split('-');
            var first = Hex(ends[0]);
            var last = Hex(ends[^1]);

            for (var y = first; y <= last; y++)
            {
                yield return (ushort)((x << 8) | y);
            }
        }
    }

    private static int Hex(string value) => int.Parse(value.Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
}

/// <summary>
/// The regions, and which of them are on (the shrouded_regions server property)
/// </summary>
public static partial class ShroudedRegions
{
    public static readonly ShroudedRegion Esper = new("esper", "Esper Mountains", EsperLandblocks);

    public static readonly ShroudedRegion OlthoiNorth = new("olthoi", "Olthoi North", OlthoiNorthLandblocks);

    public static readonly ShroudedRegion[] All = [Esper, OlthoiNorth];

    /// <summary>
    /// The region these landblocks belong to, on or off
    /// </summary>
    public static ShroudedRegion Find(LandblockId landblock) => All.FirstOrDefault(region => region.Contains(landblock.Landblock));

    /// <summary>
    /// The region at a position, if it's on
    /// </summary>
    public static ShroudedRegion FindActive(Position position)
    {
        var region = position == null ? null : Find(position.LandblockId);

        return region != null && IsOn(region) ? region : null;
    }

    public static bool IsOn(ShroudedRegion region) => IsOn(region, PropertyManager.GetString("shrouded_regions").Item);

    /// <param name="setting">The keys of the regions that are on, with commas between them</param>
    public static bool IsOn(ShroudedRegion region, string setting) =>
        !string.IsNullOrWhiteSpace(setting)
        && setting
            .Split(',', StringSplitOptions.TrimEntries)
            .Contains(region.Key, StringComparer.OrdinalIgnoreCase);
}
