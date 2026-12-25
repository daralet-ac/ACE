using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using ACE.Entity.Enum.Properties;
using ACE.Server.Entity;

namespace ACE.Server.Arena;

/// <summary>
/// A kind of rated duel, which has a rating and a record of its own: how many fight on each side (1v1, 2v2, ...)
/// </summary>
public readonly record struct ArenaBoard(int Size)
{
    public static readonly ArenaBoard OneOnOne = new ArenaBoard(1);

    /// <summary>
    /// "1v1", "3v3"
    /// </summary>
    public string Name => $"{Size}v{Size}";

    /// <summary>
    /// The name the board is kept by: "3v3 scaled". From when scaling was optional and the unscaled duels had boards of their
    /// own ("3v3"), which are retired. Characters still have those, but nothing reads them.
    /// </summary>
    public string StoredName => $"{Name} scaled";

    /// <summary>
    /// The size of a board as it is typed: "2v2". Just a number ("2") is taken too.
    /// </summary>
    public static bool TryParseSize(string text, out int size)
    {
        size = 0;

        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var parts = text.Trim().ToLowerInvariant().Split('v');

        if (parts.Length > 2 || (parts.Length == 2 && parts[0] != parts[1]))
        {
            return false;
        }

        return int.TryParse(parts[0], out size) && size >= 1 && size <= Fellowship.MaxFellows;
    }

    public override string ToString() => Name;
}

/// <summary>
/// A character's rating and record on one board
/// </summary>
public sealed class ArenaStanding
{
    public int Rating { get; set; } = ArenaElo.StartingRating;

    public int Wins { get; set; }

    public int Losses { get; set; }

    public int Draws { get; set; }

    [JsonIgnore]
    public int Duels => Wins + Losses + Draws;
}

/// <summary>
/// Where a character's boards are kept. The 1v1 board has properties of its own (ArenaScaledRating, ArenaScaledWins, ...),
/// which it had before there were teams. Every team board is kept in ArenaTeamBoards, as JSON keyed by the board's
/// StoredName, so that a new size needs nothing new on the character. ArenaRating, ArenaWins, ... are the retired unscaled 1v1 board.
/// </summary>
public static class ArenaBoards
{
    public static ArenaStanding Get(IPlayer player, ArenaBoard board)
    {
        if (board.Size == 1)
        {
            return new ArenaStanding
            {
                Rating = player.GetProperty(PropertyInt.ArenaScaledRating) ?? ArenaElo.StartingRating,
                Wins = player.GetProperty(PropertyInt.ArenaScaledWins) ?? 0,
                Losses = player.GetProperty(PropertyInt.ArenaScaledLosses) ?? 0,
                Draws = player.GetProperty(PropertyInt.ArenaScaledDraws) ?? 0
            };
        }

        return ParseTeamBoards(player.GetProperty(PropertyString.ArenaTeamBoards))
            .TryGetValue(board.StoredName, out var standing)
            ? standing
            : new ArenaStanding();
    }

    public static void Set(IPlayer player, ArenaBoard board, ArenaStanding standing)
    {
        if (board.Size == 1)
        {
            player.SetProperty(PropertyInt.ArenaScaledRating, standing.Rating);
            player.SetProperty(PropertyInt.ArenaScaledWins, standing.Wins);
            player.SetProperty(PropertyInt.ArenaScaledLosses, standing.Losses);
            player.SetProperty(PropertyInt.ArenaScaledDraws, standing.Draws);
            return;
        }

        var boards = ParseTeamBoards(player.GetProperty(PropertyString.ArenaTeamBoards));
        boards[board.StoredName] = standing;

        player.SetProperty(PropertyString.ArenaTeamBoards, WriteTeamBoards(boards));
    }

    /// <summary>
    /// Takes a character back to where they started on a board: the starting rating and no record.
    /// What they had is kept (ArenaResetBackup) for Restore. Returns false, doing nothing, if there was nothing to reset.
    /// </summary>
    public static bool Reset(IPlayer player, ArenaBoard board)
    {
        var standing = Get(player, board);

        if (standing.Duels == 0 && standing.Rating == ArenaElo.StartingRating)
        {
            return false;
        }

        var backup = ParseTeamBoards(player.GetProperty(PropertyString.ArenaResetBackup));
        backup[board.StoredName] = standing;
        player.SetProperty(PropertyString.ArenaResetBackup, WriteTeamBoards(backup));

        Set(player, board, new ArenaStanding());
        return true;
    }

    /// <summary>
    /// Gives back what the last resets took, replacing whatever the character has on those boards now. Returns the boards restored.
    /// </summary>
    public static List<ArenaBoard> Restore(IPlayer player)
    {
        var restored = new List<ArenaBoard>();

        foreach (var (name, standing) in ParseTeamBoards(player.GetProperty(PropertyString.ArenaResetBackup)))
        {
            if (TryParseStoredName(name, out var board))
            {
                Set(player, board, standing);
                restored.Add(board);
            }
        }

        player.RemoveProperty(PropertyString.ArenaResetBackup);

        return restored.OrderBy(b => b.Size).ToList();
    }

    /// <summary>
    /// Whether an admin has taken the character off the rankings (/arena top)
    /// </summary>
    public static bool IsExcluded(IPlayer player) => player.GetProperty(PropertyBool.ArenaRankingExcluded) ?? false;

    public static void SetExcluded(IPlayer player, bool excluded)
    {
        if (excluded)
        {
            player.SetProperty(PropertyBool.ArenaRankingExcluded, true);
        }
        else
        {
            player.RemoveProperty(PropertyBool.ArenaRankingExcluded);
        }
    }

    /// <summary>
    /// Every board a character has fought a rated duel on, smallest first
    /// </summary>
    public static List<(ArenaBoard Board, ArenaStanding Standing)> All(IPlayer player)
    {
        var all = new List<(ArenaBoard, ArenaStanding)>();

        var oneOnOne = Get(player, ArenaBoard.OneOnOne);

        if (oneOnOne.Duels > 0)
        {
            all.Add((ArenaBoard.OneOnOne, oneOnOne));
        }

        foreach (var (name, standing) in ParseTeamBoards(player.GetProperty(PropertyString.ArenaTeamBoards)))
        {
            if (TryParseStoredName(name, out var board) && standing.Duels > 0)
            {
                all.Add((board, standing));
            }
        }

        return all.OrderBy(b => b.Item1.Size).ToList();
    }

    /// <summary>
    /// The board kept by this name, unless it's a retired one
    /// </summary>
    internal static bool TryParseStoredName(string name, out ArenaBoard board)
    {
        board = default;

        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (words.Length != 2 || words[1] != "scaled")
        {
            return false;
        }

        if (!ArenaBoard.TryParseSize(words[0], out var size))
        {
            return false;
        }

        board = new ArenaBoard(size);
        return true;
    }

    /// <summary>
    /// The team boards in ArenaTeamBoards. Something that can't be read is taken as no boards, rather than losing the duel being recorded.
    /// </summary>
    internal static Dictionary<string, ArenaStanding> ParseTeamBoards(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new Dictionary<string, ArenaStanding>();
        }

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, ArenaStanding>>(json)
                ?? new Dictionary<string, ArenaStanding>();
        }
        catch (JsonException)
        {
            return new Dictionary<string, ArenaStanding>();
        }
    }

    internal static string WriteTeamBoards(Dictionary<string, ArenaStanding> boards)
    {
        return JsonSerializer.Serialize(boards);
    }
}
