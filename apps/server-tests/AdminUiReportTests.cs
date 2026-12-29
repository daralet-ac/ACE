using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ACE.Entity.Enum;
using ACE.Server.Entity;
using ACE.Server.Entity.AdminUi;
using ACE.Server.Managers;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class AdminUiReportTests
{
    [TestMethod]
    public void StabilityBandsMatchTheControllers()
    {
        Assert.AreEqual("Zero", AdminUiRegions.StabilityBand(-999));
        Assert.AreEqual("Zero", AdminUiRegions.StabilityBand(0));
        Assert.AreEqual("Low", AdminUiRegions.StabilityBand(1));
        Assert.AreEqual("Low", AdminUiRegions.StabilityBand(4999));
        Assert.AreEqual("Mid", AdminUiRegions.StabilityBand(5000));
        Assert.AreEqual("High", AdminUiRegions.StabilityBand(10000));
        Assert.AreEqual("High", AdminUiRegions.StabilityBand(14999));
        Assert.AreEqual("100%", AdminUiRegions.StabilityBand(15000));
    }

    [TestMethod]
    public void DifficultyTierComesFromTheChosenMods()
    {
        Assert.AreEqual(3, AdminUiCapstones.DifficultyTierFromMods(new[] { "Swarming", "Difficulty III" }));
        Assert.AreEqual(14, AdminUiCapstones.DifficultyTierFromMods(new[] { "Difficulty XIV" }));
        Assert.AreEqual(20, AdminUiCapstones.DifficultyTierFromMods(new[] { "Difficulty IX", "Difficulty XX" }));
        Assert.AreEqual(4, AdminUiCapstones.DifficultyTierFromMods(new[] { "Difficulty IV" }));
        Assert.AreEqual(0, AdminUiCapstones.DifficultyTierFromMods(new[] { "Swarming", "Inspired" }));
        Assert.AreEqual(0, AdminUiCapstones.DifficultyTierFromMods(null));
    }

    [TestMethod]
    public void CampNamesMatchWorldDb()
    {
        Assert.AreEqual("olthoi_north_camp_north_supply_level", AdminUiRegions.SupplyProperty("North"));
        Assert.AreEqual("OlthoiNorthCampWestWellSupplied", AdminUiRegions.WellSuppliedEvent("West"));
        Assert.AreEqual("OlthoiNorthCampSouthGreatlySupplied", AdminUiRegions.GreatlySuppliedEvent("South"));
    }

    /// <summary>
    /// The plugin reads these names (daralet-admin-plugin src/DaraletAdmin/Feed/ReportModels.cs), so they can't change
    /// without it.
    /// </summary>
    [TestMethod]
    public void ArenaReportJsonHasTheNamesThePluginReads()
    {
        var report = new AdminUiArenaReport(
            new List<AdminUiArenaMatch>(),
            new List<string> { "Bob" },
            new List<AdminUiArenaResult>
            {
                new AdminUiArenaResult(
                    4,
                    "Queue",
                    "Pit",
                    true,
                    false,
                    1,
                    30,
                    95,
                    1,
                    false,
                    new List<List<string>>
                    {
                        new() { "A" },
                        new() { "B" }
                    }
                ),
            }
        );

        var json = AdminUiProtocol.BuildMessages("arenas", report).JoinedJson();

        foreach (
            var name in new[]
            {
                "\"matches\":",
                "\"queue\":",
                "\"recent\":",
                "\"secondsAgo\":30",
                "\"fightSeconds\":95",
                "\"winningSide\":1",
                "\"calledOff\":false",
                "\"sides\":[[\"A\"],[\"B\"]]",
            }
        )
        {
            StringAssert.Contains(json, name);
        }
    }

    [TestMethod]
    public void AssaultReportFollowsItsPhases()
    {
        var assault = new OlthoiAssault(new OlthoiAssaultRules(60, 1, 900, 600, 1800, 10), 1000);
        assault.OnFrontKill(1, new[] { (7u, 1.0) });

        var report = OlthoiAssaultManager.DescribeForAdminUi(assault, 0, 1100);

        Assert.AreEqual("Fronts", report.Phase);
        Assert.AreEqual(800, report.SecondsLeft);
        Assert.AreEqual(new AdminUiAssaultFront("South", 1, 1, 1, true), report.Fronts[1]);
        Assert.IsFalse(report.Fronts[0].Won);

        assault.Tick(1900);
        report = OlthoiAssaultManager.DescribeForAdminUi(assault, 0, 1900);
        Assert.AreEqual("Guards", report.Phase);
        Assert.AreEqual(3, report.Guards);
        Assert.AreEqual(600, report.SecondsLeft);

        Assert.AreEqual("Rout", OlthoiAssaultManager.DescribeForAdminUi(null, 2000, 1900).Phase);
        Assert.AreEqual("None", OlthoiAssaultManager.DescribeForAdminUi(null, 0, 1900).Phase);
    }

    [TestMethod]
    public void FirestormReportFollowsItsPhases()
    {
        Assert.AreEqual(new AdminUiFirestorm("Defence", 100, 4, 14, 2), EsperFirestorm.DescribeForAdminUi(1100, 0, 1000, 4));
        Assert.AreEqual(new AdminUiFirestorm("Firestorm", 200, 9, 14, 3), EsperFirestorm.DescribeForAdminUi(0, 1200, 1000, 9));
        Assert.AreEqual("None", EsperFirestorm.DescribeForAdminUi(0, 0, 1000, 9).Phase);
    }

    /// <summary>
    /// The plugin reads these names (Feed/ReportModels.cs there, and its ReadsLiveZoneStatus test)
    /// </summary>
    [TestMethod]
    public void LiveZoneStatusJsonHasTheNamesThePluginReads()
    {
        var olthoi = new AdminUiOlthoiNorth([], [], new AdminUiAssault("Fronts", 600, [new AdminUiAssaultFront("North", 12, 30, 2, false)], 0, 0));
        StringAssert.Contains(
            AdminUiProtocol.BuildMessages("olthoinorth", olthoi).JoinedJson(),
            "\"assault\":{\"phase\":\"Fronts\",\"secondsLeft\":600,\"fronts\":[{\"camp\":\"North\",\"kills\":12,\"needed\":30,\"fighters\":2,\"won\":false}],\"guards\":0,\"guardsLeft\":0}"
        );

        var esper = new AdminUiEsper([], new AdminUiFirestorm("Defence", 100, 4, 14, 2));
        StringAssert.Contains(
            AdminUiProtocol.BuildMessages("esper", esper).JoinedJson(),
            "\"firestorm\":{\"phase\":\"Defence\",\"secondsLeft\":100,\"held\":4,\"fires\":14,\"strength\":2}"
        );
    }

    [TestMethod]
    public void EveryRequestIsGatedAtTheLevelOfItsTab()
    {
        Assert.AreEqual(AccessLevel.Sentinel, AdminUiAccess.Tabs["players"]);
        Assert.AreEqual(AccessLevel.Envoy, AdminUiAccess.Tabs["teleport"]);
        Assert.AreEqual(AccessLevel.Admin, AdminUiAccess.Tabs["tidemage"]);
        Assert.AreEqual(AccessLevel.Admin, AdminUiAccess.Tabs["olthoinorth"]);
        Assert.AreEqual(AdminUiAccess.Tabs["olthoinorth"], AdminUiAccess.Requests["olthoinorth"]);

        Assert.AreEqual(AdminUiAccess.Tabs["teleport"], AdminUiAccess.Requests["pois"]);
        Assert.AreEqual(AdminUiAccess.Tabs["arena"], AdminUiAccess.Requests["arenas"]);
        Assert.AreEqual(AdminUiAccess.Tabs["instances"], AdminUiAccess.Requests["instances"]);

        // nothing is open to players: @adminui itself needs Sentinel
        Assert.IsTrue(AdminUiAccess.Tabs.Values.All(level => level >= AccessLevel.Sentinel));
        Assert.IsTrue(AdminUiAccess.Requests.Values.All(level => level >= AccessLevel.Sentinel));
    }

    /// <summary>
    /// The plugin reads these as JSON objects (DataContractJsonSerializer with UseSimpleDictionaryFormat)
    /// </summary>
    [TestMethod]
    public void HelloSendsLevelsAsJsonObjects()
    {
        var hello = new AdminUiHello(
            1,
            "+Admin",
            "Admin",
            5,
            new Dictionary<string, int> { ["players"] = 2 },
            new Dictionary<string, int> { ["boot"] = 5 }
        );

        var json = AdminUiProtocol.BuildMessages("hello", hello).JoinedJson();

        StringAssert.Contains(json, "\"tabs\":{\"players\":2}");
        StringAssert.Contains(json, "\"commands\":{\"boot\":5}");
    }

    [TestMethod]
    public void TownEventsJsonHasTheNamesThePluginReads()
    {
        var report = new AdminUiTownEvents(
            true,
            150,
            new List<AdminUiTownUnrest> { new AdminUiTownUnrest("Holtburg", 0, 42.5, 180, 0, true, 0.1, true, 2, 3000, 2500, 4750, 75, 1200, 600) },
            new List<AdminUiTownAttack>
            {
                new AdminUiTownAttack(
                    3,
                    "Holtburg",
                    "Wave",
                    2,
                    3,
                    "drudge raiders",
                    7,
                    4,
                    250,
                    0,
                    new List<AdminUiTownDefender> { new AdminUiTownDefender("Ann", 1200, 300, 900, 5, true, false, 1, 2, 1) }
                ),
            }
        );

        var json = AdminUiProtocol.BuildMessages("townevents", report).JoinedJson();

        StringAssert.Contains(json, "\"enabled\":true,\"baseThreshold\":150,");
        StringAssert.Contains(json, "\"towns\":[{\"town\":\"Holtburg\",\"tier\":0,\"unrest\":42.5,\"threshold\":180,\"cooldownSeconds\":0,\"underAttack\":true,\"triggerChance\":0.1,\"hasEligiblePlayer\":true,"
                + "\"supplyLevel\":2,\"supply\":3000,\"supplyLevelFloor\":2500,\"supplyNextLevel\":4750,\"supplyLossPerHour\":75,"
                + "\"supplyLevelSecondsLeft\":1200,\"supplyHoldSecondsLeft\":600}]");
        StringAssert.Contains(json, "\"id\":3,\"town\":\"Holtburg\",\"phase\":\"Wave\",\"wave\":2,\"waveCount\":3,\"family\":\"drudge raiders\"");
        StringAssert.Contains(json, "\"attackersAlive\":7,\"defenders\":4,\"secondsIn\":250,\"phaseSecondsLeft\":0");
        StringAssert.Contains(
            json,
            "\"scores\":[{\"name\":\"Ann\",\"damage\":1200,\"healing\":300,\"damageTaken\":900,\"killingBlows\":5,\"member\":true,"
                + "\"creditLost\":false,\"overLevelKills\":1,\"promptsRefused\":2,\"killsAfterRefusal\":1}]"
        );
    }

    [TestMethod]
    public void TideMageJsonHasTheNamesThePluginReads()
    {
        var report = new AdminUiTideMage(
            7500,
            "Mid",
            true,
            new List<AdminUiEvent> { new AdminUiEvent("TideMageZone3", "On") }
        );

        var json = AdminUiProtocol.BuildMessages("tidemage", report).JoinedJson();

        StringAssert.Contains(json, "\"stability\":7500");
        StringAssert.Contains(json, "\"band\":\"Mid\"");
        StringAssert.Contains(json, "\"mageHouseLoaded\":true");
        StringAssert.Contains(json, "\"events\":[{\"name\":\"TideMageZone3\",\"state\":\"On\"}]");
    }

    /// <summary>
    /// The plugin reads these names (daralet-admin-plugin src/DaraletAdmin/Feed/ReportModels.cs)
    /// </summary>
    [TestMethod]
    public void SettingsJsonHasTheNamesThePluginReads()
    {
        var values = new List<AdminUiSetting> { AdminUiSettings.Value("long", "max_level", "275") };
        var docs = new List<AdminUiSettingDoc>
        {
            new AdminUiSettingDoc("long", "max_level", "275", "Set the max character level.")
        };

        var valuesJson = AdminUiProtocol.BuildMessages("settings", values).JoinedJson();
        var docsJson = AdminUiProtocol.BuildMessages("settingdocs", docs).JoinedJson();

        Assert.AreEqual("[{\"type\":\"long\",\"key\":\"max_level\",\"value\":\"275\",\"secret\":false}]", valuesJson);
        Assert.AreEqual(
            "[{\"type\":\"long\",\"key\":\"max_level\",\"default\":\"275\",\"description\":\"Set the max character level.\"}]",
            docsJson
        );
    }

    [TestMethod]
    public void SecretSettingsAreNeverSent()
    {
        Assert.IsTrue(AdminUiSettings.IsSecret("proxycheck_api_key"));
        Assert.IsTrue(AdminUiSettings.IsSecret("turbine_chat_webhook"));
        Assert.IsFalse(AdminUiSettings.IsSecret("offline_xp_passup_limit"));
        Assert.IsFalse(AdminUiSettings.IsSecret("server_motd"));

        var set = AdminUiSettings.Value("string", "proxycheck_api_key", "abc123");
        var empty = AdminUiSettings.Value("string", "proxycheck_api_key", "");

        Assert.IsTrue(set.Secret);
        Assert.IsNull(set.Value);
        Assert.AreEqual("", empty.Value);
    }

    /// <summary>
    /// The plugin sends values back as they came, so they have to be what /modifybool, /modifylong and /modifydouble read
    /// </summary>
    [TestMethod]
    public void SettingValuesParseBackToThemselves()
    {
        Assert.IsTrue(bool.Parse(AdminUiSettings.Format(true)));
        Assert.AreEqual(1_000_000_000L, long.Parse(AdminUiSettings.Format(1_000_000_000L)));
        Assert.AreEqual("0.04", AdminUiSettings.Format(0.04));
        Assert.AreEqual(0.1 + 0.2, double.Parse(AdminUiSettings.Format(0.1 + 0.2), CultureInfo.InvariantCulture));
    }

    [TestMethod]
    public void SettingDocsListEveryDefaultProperty()
    {
        var docs = AdminUiSettings.GetDocs();

        var expected =
            DefaultPropertyManager.DefaultBooleanProperties.Count
            + DefaultPropertyManager.DefaultLongProperties.Count
            + DefaultPropertyManager.DefaultDoubleProperties.Count
            + DefaultPropertyManager.DefaultStringProperties.Count;

        Assert.AreEqual(expected, docs.Count);
        Assert.IsTrue(docs.Any(d => d.Type == "double" && d.Key == "xp_modifier" && d.Default == "1"));
    }

    [TestMethod]
    public void SettingsAreAdminOnly()
    {
        Assert.AreEqual(AccessLevel.Admin, AdminUiAccess.Tabs["settings"]);
        Assert.AreEqual(AccessLevel.Admin, AdminUiAccess.Requests["settings"]);
        Assert.AreEqual(AccessLevel.Admin, AdminUiAccess.Requests["settingdocs"]);
    }
}
