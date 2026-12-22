using MySqlConnector;

namespace ACE.MarketApi;

/// <summary>
/// Live standings for the Daralet End of Beta Event, for the website's event page. The game server keeps each account's
/// points as account quests in ace_shard.account_quest_registry (the count is num_times_completed); the names below
/// must match apps/server/Managers/EndOfBetaEvent.cs (PointsQuest, LoginQuest, Tiers).
///
/// Points belong to an account, so each account is shown by the name of its most recently played character. Only
/// player accounts count (accessLevel &lt;= 1, as on the leaderboards), and an account whose shown character an admin
/// has taken off the general boards (@leaderboard exclude) is left off the rankings but still counted in the totals.
/// </summary>
public class EndOfBetaRepository
{
    private const string ArenaPointsQuest = "ACCOUNT_EndOfBetaArenaPoints";
    private const string CapstonePointsQuest = "ACCOUNT_EndOfBetaCapstonePoints";
    private const string MarketListingsPointsQuest = "ACCOUNT_EndOfBetaMarketListingsPoints";
    private const string MarketPurchasesPointsQuest = "ACCOUNT_EndOfBetaMarketPurchasesPoints";
    private const string LoginQuest = "ACCOUNT_EndOfBetaEventLogin";

    private const int PropertyBoolLeaderboardExcluded = 9019;

    public static readonly int[] Tiers = [10, 50, 100];

    private readonly DatabaseOptions _dbOptions;

    public EndOfBetaRepository(DatabaseOptions dbOptions)
    {
        _dbOptions = dbOptions;
    }

    public async Task<EndOfBetaStandings> GetStandingsAsync(int limit, CancellationToken ct)
    {
        limit = Math.Clamp(limit, 1, 100);

        await using var connection = new MySqlConnection(_dbOptions.ShardConnectionString);
        await connection.OpenAsync(ct);

        // One row per player account that has any event quest, with its most recently played character
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = $"""
            SELECT p.arena, p.capstone, p.listings, p.purchases, p.login, r.name,
                   EXISTS (SELECT 1 FROM biota_properties_bool lx
                           WHERE lx.object_Id = r.id AND lx.type = @excludedType AND lx.value = 1) AS excluded
            FROM (
                SELECT q.account_id,
                       COALESCE(MAX(CASE WHEN q.quest_name = @arena THEN q.num_times_completed END), 0) AS arena,
                       COALESCE(MAX(CASE WHEN q.quest_name = @capstone THEN q.num_times_completed END), 0) AS capstone,
                       COALESCE(MAX(CASE WHEN q.quest_name = @listings THEN q.num_times_completed END), 0) AS listings,
                       COALESCE(MAX(CASE WHEN q.quest_name = @purchases THEN q.num_times_completed END), 0) AS purchases,
                       MAX(CASE WHEN q.quest_name = @login AND q.num_times_completed > 0 THEN 1 ELSE 0 END) AS login
                FROM account_quest_registry q
                WHERE q.quest_name IN (@arena, @capstone, @listings, @purchases, @login)
                GROUP BY q.account_id
            ) p
            JOIN {_dbOptions.AuthDatabase}.account a ON a.accountId = p.account_id
            LEFT JOIN (
                SELECT c.account_Id, c.id, c.name,
                       ROW_NUMBER() OVER (PARTITION BY c.account_Id ORDER BY c.last_Login_Timestamp DESC, c.id DESC) AS rn
                FROM `character` c
                WHERE c.is_Deleted = 0
            ) r ON r.account_Id = p.account_id AND r.rn = 1
            WHERE a.accessLevel <= 1
            """;
        cmd.Parameters.AddWithValue("@arena", ArenaPointsQuest);
        cmd.Parameters.AddWithValue("@capstone", CapstonePointsQuest);
        cmd.Parameters.AddWithValue("@listings", MarketListingsPointsQuest);
        cmd.Parameters.AddWithValue("@purchases", MarketPurchasesPointsQuest);
        cmd.Parameters.AddWithValue("@login", LoginQuest);
        cmd.Parameters.AddWithValue("@excludedType", PropertyBoolLeaderboardExcluded);

        var accounts = new List<AccountPoints>();
        await using (var reader = await cmd.ExecuteReaderAsync(ct))
        {
            while (await reader.ReadAsync(ct))
            {
                var nameOrdinal = reader.GetOrdinal("name");
                accounts.Add(new AccountPoints(
                    reader.IsDBNull(nameOrdinal) ? null : reader.GetString(nameOrdinal),
                    reader.GetBoolean("excluded"),
                    reader.GetBoolean("login"),
                    reader.GetInt32("arena"),
                    reader.GetInt32("capstone"),
                    reader.GetInt32("listings"),
                    reader.GetInt32("purchases")));
            }
        }

        return new EndOfBetaStandings
        {
            Tiers = Tiers,
            Participants = accounts.Count,
            LoginUnlocks = accounts.Count(a => a.Login),
            Tracks =
            [
                BuildTrack("arena", "Arena", accounts, a => a.Arena, limit),
                BuildTrack("capstone", "Capstone", accounts, a => a.Capstone, limit),
                BuildTrack("market", "Market", accounts, a => a.Listings + a.Purchases, limit),
            ],
        };
    }

    private static EndOfBetaTrack BuildTrack(string key, string name, List<AccountPoints> accounts, Func<AccountPoints, int> points, int limit)
    {
        var ranked = accounts
            .Where(a => points(a) > 0 && a.CharacterName != null && !a.Excluded)
            .OrderByDescending(points)
            .ThenBy(a => a.CharacterName, StringComparer.OrdinalIgnoreCase)
            .Take(limit)
            .ToList();

        var leaders = new List<EndOfBetaLeader>();
        var rank = 0;
        var previous = -1;
        for (var i = 0; i < ranked.Count; i++)
        {
            var value = points(ranked[i]);

            // tied points share a rank (1, 2, 2, 4)
            if (value != previous)
            {
                rank = i + 1;
                previous = value;
            }

            leaders.Add(new EndOfBetaLeader { Rank = rank, CharacterName = ranked[i].CharacterName!, Points = value });
        }

        return new EndOfBetaTrack
        {
            Key = key,
            Name = name,
            TotalPoints = accounts.Sum(a => (long)points(a)),
            Unlocks = Tiers.Select(t => new EndOfBetaTierCount { Tier = t, Accounts = accounts.Count(a => points(a) >= t) }).ToList(),
            Leaders = leaders,
        };
    }

    private sealed record AccountPoints(string? CharacterName, bool Excluded, bool Login, int Arena, int Capstone, int Listings, int Purchases);
}

public class EndOfBetaStandings
{
    public int[] Tiers { get; set; } = [];

    /// <summary>
    /// Player accounts that have taken part: logged in during the event or earned any point
    /// </summary>
    public int Participants { get; set; }

    public int LoginUnlocks { get; set; }
    public List<EndOfBetaTrack> Tracks { get; set; } = [];
}

public class EndOfBetaTrack
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public long TotalPoints { get; set; }

    /// <summary>
    /// How many accounts have reached each reward tier
    /// </summary>
    public List<EndOfBetaTierCount> Unlocks { get; set; } = [];

    public List<EndOfBetaLeader> Leaders { get; set; } = [];
}

public class EndOfBetaTierCount
{
    public int Tier { get; set; }
    public int Accounts { get; set; }
}

public class EndOfBetaLeader
{
    public int Rank { get; set; }
    public string CharacterName { get; set; } = "";
    public int Points { get; set; }
}
