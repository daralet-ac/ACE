namespace ACE.Database.Models.World;

/// <summary>
/// One thing in the world that depends on whether a content switch is on or off. Without a rule, the world is the same either way.
/// </summary>
public partial class ContentSwitch
{
    /// <summary>
    /// The server's bool property that decides, e.g. direlands_enabled
    /// </summary>
    public string Switch { get; set; }

    /// <summary>
    /// What Target is: "instance" (a landblock_instance guid), "encounter" (a cell of Landblock, 256 * cell_X + cell_Y)
    /// or "weenie" (every use of a weenie)
    /// </summary>
    public string Kind { get; set; }

    /// <summary>
    /// The landblock of an encounter; 0 for the other kinds
    /// </summary>
    public int Landblock { get; set; }

    public uint Target { get; set; }

    /// <summary>
    /// The weenie used while the switch is off. Null leaves it as it is, 0 places nothing.
    /// </summary>
    public uint? OffWeenie { get; set; }

    /// <summary>
    /// The weenie used while the switch is on. Null leaves it as it is, 0 places nothing.
    /// </summary>
    public uint? OnWeenie { get; set; }
}
