using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ACE.Server.Commands.Handlers;
using ACE.Server.Network;
using ACE.Server.WorldObjects;

namespace ACE.Server.Commands.DeveloperCommands;

/// <summary>
/// Finds an item for the developer item commands (/usewith, /wield, /merge, /examine, /propertydump) from chat text:
/// a guid such as 0x80001490, or an item name. Names match the player's own items, exactly first, then by part of the name.
/// </summary>
public static class ItemLookup
{
    /// <summary>
    /// Splits "a on b" at the first separator word, ignoring case. False if the word isn't there or a side is empty.
    /// </summary>
    public static bool TrySplit(string text, string separator, out string first, out string second)
    {
        first = null;
        second = null;

        var marker = $" {separator} ";
        var index = text.IndexOf(marker, StringComparison.OrdinalIgnoreCase);

        if (index < 0)
        {
            return false;
        }

        first = text[..index].Trim();
        second = text[(index + marker.Length)..].Trim();

        return first.Length > 0 && second.Length > 0;
    }

    /// <summary>
    /// Reads a guid written as 0x80001490 or as a plain number.
    /// </summary>
    public static bool TryParseGuid(string text, out uint guid)
    {
        if (text.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            return uint.TryParse(text[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out guid);
        }

        return uint.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out guid);
    }

    /// <summary>
    /// The indexes of the names that match: every exact match (ignoring case), or if there are none,
    /// every name that contains the text.
    /// </summary>
    public static List<int> MatchNames(IReadOnlyList<string> names, string text)
    {
        var exact = new List<int>();
        var partial = new List<int>();

        for (var i = 0; i < names.Count; i++)
        {
            var name = names[i] ?? "";

            if (name.Equals(text, StringComparison.OrdinalIgnoreCase))
            {
                exact.Add(i);
            }
            else if (name.Contains(text, StringComparison.OrdinalIgnoreCase))
            {
                partial.Add(i);
            }
        }

        return exact.Count > 0 ? exact : partial;
    }

    /// <summary>
    /// Finds the item, telling the player in chat what was picked or why nothing was.
    /// A guid can be anything the player can see; a name only matches the player's own items.
    /// </summary>
    public static WorldObject Find(Session session, string text)
    {
        var player = session.Player;

        if (TryParseGuid(text, out var guid))
        {
            var byGuid = player.FindObject(guid, Player.SearchLocations.Everywhere, out _, out _, out _);

            if (byGuid == null)
            {
                CommandHandlerHelper.WriteOutputInfo(session, $"Nothing found with guid 0x{guid:X8}.");
            }

            return byGuid;
        }

        var possessions = player.GetAllPossessions();
        var matches = MatchNames(possessions.Select(p => p.Name).ToList(), text);

        if (matches.Count == 0)
        {
            CommandHandlerHelper.WriteOutputInfo(session, $"You have nothing named \"{text}\".");
            return null;
        }

        var item = possessions[matches[0]];

        if (matches.Count > 1)
        {
            var others = string.Join(", ", matches.Skip(1).Take(5).Select(i => $"{possessions[i].Name} 0x{possessions[i].Guid.Full:X8}"));
            CommandHandlerHelper.WriteOutputInfo(
                session,
                $"{matches.Count} items match \"{text}\". Using {item.Name} 0x{item.Guid.Full:X8}. Others: {others}"
            );
        }

        return item;
    }

    public static string Describe(WorldObject item) => $"{item.Name} (0x{item.Guid.Full:X8})";
}
