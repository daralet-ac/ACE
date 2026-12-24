using System;
using System.Collections.Generic;
using System.Linq;
using ACE.Common;
using Serilog;

namespace ACE.Server.Factories.Entity;

public enum ChanceTableType
{
    Chance,
    Weight
}

public class ChanceTable<T> : List<(T result, float chance)>
{
    // The entries in the order they are rolled, null until the first roll. Landblocks tick in parallel and share the static
    // tables, so this is a copy: sorting the list itself would break any other thread that is reading it.
    // Entries added after the first roll are not rolled.
    private volatile (T result, float chance)[] verifiedEntries;
    private readonly object verifyLock = new object();
    private ChanceTableType TableType;
    private float TotalWeight = 1.0f;
    private const decimal threshold = 0.0000001M;

    private readonly ILogger _log = Log.ForContext<ChanceTable<T>>();

    public ChanceTable(ChanceTableType tableType = ChanceTableType.Chance)
    {
        TableType = tableType;
    }

    private static int CompareByInverseChance((T result, float chance) x, (T result, float chance) y)
    {
        return -x.chance.CompareTo(y.chance);
    }

    private (T result, float chance)[] GetVerifiedEntries()
    {
        return verifiedEntries ?? VerifyTable();
    }

    private (T result, float chance)[] VerifyTable()
    {
        lock (verifyLock)
        {
            if (verifiedEntries != null)
            {
                return verifiedEntries;
            }

            var entries = ToArray();
            Array.Sort(entries, CompareByInverseChance); // Sort the entries to make sure the smallest chances are at the end so qualityMod can work properly.

            if (TableType == ChanceTableType.Weight)
            {
                var totalWeight = 0.0f;
                foreach (var entry in entries)
                {
                    totalWeight += entry.chance;
                }
                TotalWeight = totalWeight;
            }
            else
            {
                var total = 0.0M;

                foreach (var entry in entries)
                {
                    total += (decimal)(entry.chance);
                }

                if (Math.Abs(1.0M - total) > threshold)
                {
                    _log.Error($"Chance table adds up to {total}, expected 1.0: {string.Join(", ", entries)}");
                }
            }

            // last, so no other thread sees the entries before TotalWeight is set
            verifiedEntries = entries;

            return entries;
        }
    }

    public T PseudoRandomRoll(int seed)
    {
        var entries = GetVerifiedEntries();

        var total = 0.0f;

        var random = new Random(seed);
        var rng = random.NextDouble();

        foreach (var entry in entries)
        {
            total += entry.chance / TotalWeight;

            if (rng < total)
            {
                return entry.result;
            }
        }

        //Console.WriteLine($"Rolled {rng}, everything >= {total}");

        return entries.Last(i => i.chance > 0).result;
    }

    public T Roll(float qualityMod = 0.0f, bool invertedQualityMod = false)
    {
        var entries = GetVerifiedEntries();

        var total = 0.0f;

        double rng;
        if (invertedQualityMod)
        {
            if (qualityMod >= 0)
            {
                rng = ThreadSafeRandom.Next(0.0f, 1.0f - qualityMod);
            }
            else
            {
                rng = ThreadSafeRandom.Next(-qualityMod, 1.0f);
            }
        }
        else
        {
            if (qualityMod >= 0)
            {
                rng = ThreadSafeRandom.Next(qualityMod, 1.0f);
            }
            else
            {
                rng = ThreadSafeRandom.Next(0.0f, Math.Max(1.0f + qualityMod, 0.0f));
            }
        }

        foreach (var entry in entries)
        {
            total += entry.chance / TotalWeight;

            if (rng < total)
            {
                return entry.result;
            }
        }

        //Console.WriteLine($"Rolled {rng}, everything >= {total}");

        return entries.Last(i => i.chance > 0).result;
    }
}
