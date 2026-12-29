using System;
using System.Collections.Generic;
using System.Linq;

namespace ACE.Server.Entity;

public enum OlthoiAssaultPhase
{
    None,

    /// <summary>
    /// Each camp's soldiers push out: kill enough on a front to win it
    /// </summary>
    Fronts,

    /// <summary>
    /// The Matron Guards are out: fewer of them for every front won
    /// </summary>
    Guards,
}

/// <param name="FrontKills">The most kills a front ever needs</param>
/// <param name="KillsPerPlayer">The kills a front needs for each player who fights on it, up to FrontKills</param>
public record OlthoiAssaultRules(
    int FrontKills,
    int KillsPerPlayer,
    double FrontSeconds,
    double GuardSeconds,
    double RoutSeconds,
    double GuardCredit
);

/// <summary>
/// One run of the Fists' Assault on the olthoi of Olthoi North, from the call to the rout. Holds no game objects:
/// OlthoiAssaultManager drives it and does what it says.
/// </summary>
public class OlthoiAssault
{
    public const int Fronts = 3;

    private readonly OlthoiAssaultRules _rules;
    private readonly int[] _kills = new int[Fronts];
    private readonly bool[] _won = new bool[Fronts];
    private readonly Dictionary<uint, double>[] _fighters = [new(), new(), new()];
    private readonly Dictionary<uint, double> _credit = new();
    private double _phaseEnds;

    public OlthoiAssaultPhase Phase { get; private set; } = OlthoiAssaultPhase.Fronts;

    /// <summary>
    /// The Matron Guards broke, and the rout began
    /// </summary>
    public bool Won { get; private set; }

    /// <summary>
    /// How many Matron Guards came out, and how many still stand
    /// </summary>
    public int Guards { get; private set; }

    public int GuardsLeft { get; private set; }

    public int FrontsWon => _won.Count(won => won);

    public OlthoiAssault(OlthoiAssaultRules rules, double now)
    {
        _rules = rules;
        _phaseEnds = now + rules.FrontSeconds;
    }

    public bool IsFrontWon(int front) => _won[front];

    public int Kills(int front) => _kills[front];

    /// <summary>
    /// How many players have done any damage that counted on the front
    /// </summary>
    public int Fighters(int front) => _fighters[front].Count;

    /// <summary>
    /// Seconds until the phase runs out of time
    /// </summary>
    public double SecondsLeft(double now) => Math.Max(0, _phaseEnds - now);

    /// <summary>
    /// More for every player with at least one whole kill on the front, so one player can win it and a crowd still has a fight
    /// </summary>
    public int KillsNeeded(int front) =>
        Math.Min(
            _rules.FrontKills,
            _rules.KillsPerPlayer * Math.Max(1, _fighters[front].Values.Count(kills => kills >= 0.999))
        );

    /// <summary>
    /// An olthoi of a front died. It only counts if a player helped: the camp's soldiers can't win a front by themselves
    /// </summary>
    /// <param name="shares">Each player's share of the damage, 0 to 1</param>
    public void OnFrontKill(int front, IReadOnlyCollection<(uint Player, double Share)> shares)
    {
        if (Phase != OlthoiAssaultPhase.Fronts || front is < 0 or >= Fronts || IsFrontWon(front) || shares.Count == 0)
        {
            return;
        }

        _kills[front]++;
        AddCredit(_credit, shares, 1);
        AddCredit(_fighters[front], shares, 1);

        // once won it stays won, however many join
        _won[front] = _kills[front] >= KillsNeeded(front);
    }

    public void OnGuardKill(IEnumerable<(uint Player, double Share)> shares)
    {
        if (Phase != OlthoiAssaultPhase.Guards || GuardsLeft <= 0)
        {
            return;
        }

        GuardsLeft--;
        AddCredit(_credit, shares, _rules.GuardCredit);
    }

    private static void AddCredit(
        Dictionary<uint, double> credit,
        IEnumerable<(uint Player, double Share)> shares,
        double worth
    )
    {
        foreach (var (player, share) in shares)
        {
            credit[player] = credit.GetValueOrDefault(player) + share * worth;
        }
    }

    /// <summary>
    /// Moves on to the next phase when it's time. True if it did.
    /// </summary>
    public bool Tick(double now)
    {
        switch (Phase)
        {
            case OlthoiAssaultPhase.Fronts when FrontsWon == Fronts || now >= _phaseEnds:
                if (FrontsWon == 0)
                {
                    Phase = OlthoiAssaultPhase.None;
                    return true;
                }

                Guards = GuardsLeft = Fronts + 1 - FrontsWon;
                Phase = OlthoiAssaultPhase.Guards;
                _phaseEnds = now + _rules.GuardSeconds;
                return true;

            case OlthoiAssaultPhase.Guards when GuardsLeft == 0 || now >= _phaseEnds:
                Won = GuardsLeft == 0;
                Phase = OlthoiAssaultPhase.None;
                return true;

            default:
                return false;
        }
    }

    /// <summary>
    /// The players who did enough: standing in camp earns nothing
    /// </summary>
    public List<uint> GetCredited(double minimum) =>
        _credit.Where(entry => entry.Value >= minimum).Select(entry => entry.Key).ToList();
}
