using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ACE.Entity;
using ACE.Server.Managers;

namespace ACE.Server.Entity;

/// <summary>
/// An outdoor region that asks for the Shroud above shrouded_region_free_level, by landblock instead of by circle like the
/// resonance zones. The outermost landblocks only warn; further in, players without it are sent back.
/// </summary>
public class ShroudedRegion
{
    /// <summary>
    /// What shrouded_regions calls it
    /// </summary>
    public string Key { get; }

    public string Name { get; }

    /// <summary>
    /// Where players are sent when the server doesn't know where they came in (map coordinates, outside the region)
    /// </summary>
    public (float NorthSouth, float EastWest) Exit { get; }

    private readonly HashSet<ushort> _landblocks;
    private readonly HashSet<ushort> _edge;

    public ShroudedRegion(
        string key,
        string name,
        (float NorthSouth, float EastWest) exit,
        IEnumerable<string> landblockRows
    )
    {
        Key = key;
        Name = name;
        Exit = exit;
        _landblocks = landblockRows.SelectMany(ParseRow).ToHashSet();
        _edge = _landblocks.Where(TouchesOutside).ToHashSet();
    }

    public int Count => _landblocks.Count;

    /// <param name="landblock">The landblock's X and Y, e.g. 0x72CC</param>
    public bool Contains(ushort landblock) => _landblocks.Contains(landblock);

    /// <summary>
    /// In the region, with a landblock that isn't next to it
    /// </summary>
    public bool IsEdge(ushort landblock) => _edge.Contains(landblock);

    private bool TouchesOutside(ushort landblock)
    {
        var x = landblock >> 8;
        var y = landblock & 0xFF;

        for (var dx = -1; dx <= 1; dx++)
        {
            for (var dy = -1; dy <= 1; dy++)
            {
                if (
                    x + dx is < 0 or > 0xFF
                    || y + dy is < 0 or > 0xFF
                    || !_landblocks.Contains((ushort)(((x + dx) << 8) | (y + dy)))
                )
                {
                    return true;
                }
            }
        }

        return false;
    }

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
    public static readonly ShroudedRegion Esper = new("esper", "Esper Mountains", (59.8f, -4.2f), EsperLandblocks);

    public static readonly ShroudedRegion OlthoiNorth = new(
        "olthoi",
        "Olthoi North",
        (33.6f, 56.8f), // Arwic
        OlthoiNorthLandblocks
    );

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
