using System.Collections.Generic;
using ACE.Entity.Enum.Properties;

namespace ACE.Server.Entity;

/// <summary>
/// The stats an item has instead of its own while it's worn in an arena match (LootGenerationFactory.GetArenaStats).
/// They are read over the item's own (WorldObject.GetProperty) and never saved, so whatever happens to the server or the
/// match, the item itself hasn't changed. A null value means the item doesn't have the stat for the match.
/// </summary>
public sealed class MatchStats
{
    public Dictionary<PropertyInt, int?> Ints { get; } = [];

    public Dictionary<PropertyFloat, double?> Floats { get; } = [];
}
