namespace ACE.Server.Entity;

public static partial class ShroudedRegions
{
    // Landblock lists, one row for each landblock X: "X: Y Y-Y", in hex. Properties, because static fields in two files have
    // no set order, and the regions are made from these.

    /// <summary>
    /// The Highlands, Upper Slopes and Summit of the Esper Mountains, from daralet-design
    /// world/shrouded-zones-map/esper-shroud-landblocks.csv. Leaves out Stonehold, Crater Village and the Mountain Retreat.
    /// </summary>
    private static string[] EsperLandblocks =>
    [
        "64: C5-C7",
        "65: C5-C8",
        "66: C6-C8 DB-DC",
        "67: C5-C7 DA-DD",
        "68: C5-C8 D9-DD",
        "69: C5-CE D0-D1 D3-DE",
        "6A: C5-D1 D4-DE",
        "6B: C5-D1 D4-DE",
        "6C: C4-DE E1-E5 E7-E8",
        "6D: C5-DF E1-E9",
        "6E: C7-DF E2-E9",
        "6F: C7-EA",
        "70: C5-EA",
        "71: C3-EA",
        "72: C5-C7 CA-E9",
        "73: C6-C7 C9-E9",
        "74: C6-C7 C9-E8 EA-ED",
        "75: C7 C9-E5 EA-ED",
        "76: C9-E5 EA-EC",
        "77: C7-E5 EA-EB",
        "78: C8-E4",
        "79: C9-E2 EF-F1",
        "7A: CC-CF D1-E2 EE-F1",
        "7B: CC-CF D1-DF EF-F1",
        "7C: D3-DE",
        "7D: D4-DF",
        "7E: D4-DF F1-F3",
        "7F: D4-DD F1-F3",
        "80: D3-DC",
        "81: D3-DC",
        "82: D0-DC",
        "83: D0-DA DC-DD",
        "84: D1-D9",
        "85: D0-D8",
        "86: D0-D7",
        "87: D0-D6",
        "88: D1-D6",
        "89: D0-D5 DA",
        "8A: DA-DB",
        "8B: D5-D6",
        "8C: D4-D6",
        "8D: D5-D6",
        "8E: D6-D7",
        "8F: D7",
        "9D: E8-E9",
        "9E: E9",
    ];

    /// <summary>
    /// Every landblock named "Olthoi North - ..." in world-db, and the ones they enclose, such as the three camps
    /// </summary>
    private static string[] OlthoiNorthLandblocks =>
    [
        "BC: BC-C0",
        "BD: BB-C1",
        "BE: BA-C3 C8-CA",
        "BF: B8-C4 C8-CA",
        "C0: B7-CC",
        "C1: B6-D0",
        "C2: B6-D3",
        "C3: B5-D3",
        "C4: B5-D4",
        "C5: B5-D5",
        "C6: B5-D7",
        "C7: B5-D7",
        "C8: B5-D9",
        "C9: B6-DA",
        "CA: B6-DA",
        "CB: B6-DB",
        "CC: B6-DB",
        "CD: B6-DA",
        "CE: B6-D9",
        "CF: B6-D9",
        "D0: B7-D8",
        "D1: B8-D8",
        "D2: B8-D7",
        "D3: B8-D7",
        "D4: B9-D6",
        "D5: B8-D5",
        "D6: B8-D5",
        "D7: B8-D5",
        "D8: B7-D5",
        "D9: BB-D4",
        "DA: BD-D3",
        "DB: BD-D3",
        "DC: BE-D3",
        "DD: C1-D3",
        "DE: C3-D3",
        "DF: C4-D0",
        "E0: CA-CC",
    ];
}
