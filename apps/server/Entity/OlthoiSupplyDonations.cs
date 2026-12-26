using System;
using System.Linq;
using ACE.Common;
using ACE.Server.Entity.AdminUi;
using ACE.Server.Managers;
using ACE.Server.WorldObjects;
using Serilog;

namespace ACE.Server.Entity;

/// <summary>
/// What a donation to an Olthoi North camp is worth. Every donation is logged and counted in the camp's recent average,
/// and with olthoi_supply_adaptive on, a camp that gets few donations counts each for more and a busy camp for less.
/// Sacs, XP and patrol credit are the quartermaster's own emotes and never change.
/// </summary>
public static class OlthoiSupplyDonations
{
    private static readonly ILogger _log = Log.ForContext(typeof(OlthoiSupplyDonations));

    // two camps' donations can come from different landblock threads
    private static readonly object _lock = new();

    /// <param name="TargetPerHour">Donations per hour, in supply points, at which a donation is worth its normal amount</param>
    /// <param name="MaxDonation">The most supply points one donation can add, whatever it's worth</param>
    public record Settings(
        double TargetPerHour,
        double Exponent,
        double MinWorth,
        double MaxWorth,
        long MaxDonation,
        double AverageHours
    );

    public static string AverageProperty(string camp) => $"olthoi_north_camp_{camp.ToLowerInvariant()}_supply_average";

    public static string AverageTimeProperty(string camp) =>
        $"olthoi_north_camp_{camp.ToLowerInvariant()}_supply_average_time";

    /// <summary>
    /// The camp a server property is the supply level of, or null if it's another property
    /// </summary>
    public static string GetCamp(string property) =>
        property == null
            ? null
            : AdminUiRegions.OlthoiNorthCamps.FirstOrDefault(camp =>
                AdminUiRegions.SupplyProperty(camp).Equals(property, StringComparison.OrdinalIgnoreCase)
            );

    /// <summary>
    /// The recent donations per hour once some hours have passed without any
    /// </summary>
    public static double Decay(double average, double hours, double averageHours) =>
        averageHours <= 0 ? 0 : average * Math.Exp(-Math.Max(0, hours) / averageHours);

    /// <summary>
    /// How many times its normal amount a donation is worth: (target / average) ^ exponent, within the limits
    /// </summary>
    public static double Worth(double average, Settings settings)
    {
        // a camp nobody has given to counts the most
        var worth = average <= 0 ? settings.MaxWorth : Math.Pow(settings.TargetPerHour / average, settings.Exponent);

        return Math.Max(settings.MinWorth, Math.Min(settings.MaxWorth, worth));
    }

    /// <summary>
    /// The supply points a donation adds: at least 1, and never more than one donation may
    /// </summary>
    public static long Points(long amount, double worth, Settings settings) =>
        Math.Max(1, Math.Min(settings.MaxDonation, (long)Math.Round(amount * worth)));

    /// <summary>
    /// How a captain puts what the camp's donations are worth
    /// </summary>
    public static string Need(double worth) =>
        worth >= 1.5 ? "short"
        : worth > 0.67 ? "steady"
        : "well-stocked";

    /// <summary>
    /// A player gave something to a camp. Returns the supply points it adds, and counts it in the camp's average.
    /// </summary>
    public static long Donate(string camp, long amount, WorldObject source, Player donor)
    {
        lock (_lock)
        {
            var settings = GetSettings();
            var now = (long)Time.GetUnixTime();
            var average = GetAverage(camp, now, settings);
            var adaptive = PropertyManager.GetBool("olthoi_supply_adaptive").Item;
            var worth = Worth(average, settings);
            var points = adaptive ? Points(amount, worth, settings) : amount;

            // the average counts the normal amount, so what a donation is worth never feeds back into itself
            var newAverage = settings.AverageHours <= 0 ? 0 : average + amount / settings.AverageHours;

            PropertyManager.ModifyDouble(AverageProperty(camp), newAverage);
            PropertyManager.ModifyLong(AverageTimeProperty(camp), now);

            _log.Information(
                "[OLTHOI SUPPLY] {Camp}: {Donor} gave {Amount} to {Source}, adding {Points} to {Level} (average {Average:F2} per hour, worth {Worth:F2}, adaptive {Adaptive})",
                camp,
                donor?.Name ?? "nobody",
                amount,
                source?.Name,
                points,
                PropertyManager.GetLong(AdminUiRegions.SupplyProperty(camp)).Item,
                newAverage,
                worth,
                adaptive
            );

            return points;
        }
    }

    /// <summary>
    /// What a donation to the camp is worth now: 1 while olthoi_supply_adaptive is off
    /// </summary>
    public static double GetWorth(string camp)
    {
        if (!PropertyManager.GetBool("olthoi_supply_adaptive").Item)
        {
            return 1.0;
        }

        var settings = GetSettings();

        return Worth(GetAverage(camp, (long)Time.GetUnixTime(), settings), settings);
    }

    private static double GetAverage(string camp, long now, Settings settings)
    {
        var average = PropertyManager.GetDouble(AverageProperty(camp)).Item;
        var since = PropertyManager.GetLong(AverageTimeProperty(camp)).Item;

        return since <= 0 ? 0 : Decay(average, (now - since) / 3600.0, settings.AverageHours);
    }

    private static Settings GetSettings() =>
        new(
            PropertyManager.GetDouble("olthoi_supply_target_per_hour").Item,
            PropertyManager.GetDouble("olthoi_supply_exponent").Item,
            PropertyManager.GetDouble("olthoi_supply_min_worth").Item,
            PropertyManager.GetDouble("olthoi_supply_max_worth").Item,
            PropertyManager.GetLong("olthoi_supply_max_donation").Item,
            PropertyManager.GetDouble("olthoi_supply_average_hours").Item
        );
}
