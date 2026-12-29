using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Timers;
using ACE.Database;
using ACE.Server.Factories.Tables.Cantrips;
using Serilog;

namespace ACE.Server.Managers;

public static class PropertyManager
{
    private static readonly ILogger _log = Log.ForContext(typeof(PropertyManager));

    // caching internally to the server
    private static readonly ConcurrentDictionary<string, ConfigurationEntry<bool>> CachedBooleanSettings =
        new ConcurrentDictionary<string, ConfigurationEntry<bool>>();
    private static readonly ConcurrentDictionary<string, ConfigurationEntry<long>> CachedLongSettings =
        new ConcurrentDictionary<string, ConfigurationEntry<long>>();
    private static readonly ConcurrentDictionary<string, ConfigurationEntry<double>> CachedDoubleSettings =
        new ConcurrentDictionary<string, ConfigurationEntry<double>>();
    private static readonly ConcurrentDictionary<string, ConfigurationEntry<string>> CachedStringSettings =
        new ConcurrentDictionary<string, ConfigurationEntry<string>>();

    private static Timer _workerThread;

    /// <summary>
    /// Initializes the PropertyManager.
    /// Run this only once per server instance.
    /// </summary>
    /// <param name="loadDefaultValues">Should we use the DefaultPropertyManager to load the default properties for keys?</param>
    public static void Initialize(bool loadDefaultValues = true)
    {
        if (loadDefaultValues)
        {
            DefaultPropertyManager.LoadDefaultProperties();
        }

        LoadPropertiesFromDB();

        if (Program.IsRunningInContainer && !GetString("content_folder").Equals("/ace/Content"))
        {
            ModifyString("content_folder", "/ace/Content");
        }

        _workerThread = new Timer(300000);
        _workerThread.Elapsed += DoWork;
        _workerThread.AutoReset = true;
        _workerThread.Start();
    }

    /// <summary>
    /// Loads the variables from the database directly into the cache.
    /// </summary>
    private static void LoadPropertiesFromDB()
    {
        foreach (var i in DatabaseManager.ShardConfig.GetAllBools())
        {
            CachedBooleanSettings[i.Key] = new ConfigurationEntry<bool>(false, i.Value, i.Description);
        }

        foreach (var i in DatabaseManager.ShardConfig.GetAllLongs())
        {
            CachedLongSettings[i.Key] = new ConfigurationEntry<long>(false, i.Value, i.Description);
        }

        foreach (var i in DatabaseManager.ShardConfig.GetAllDoubles())
        {
            CachedDoubleSettings[i.Key] = new ConfigurationEntry<double>(false, i.Value, i.Description);
        }

        foreach (var i in DatabaseManager.ShardConfig.GetAllStrings())
        {
            CachedStringSettings[i.Key] = new ConfigurationEntry<string>(false, i.Value, i.Description);
        }
    }

    /// <summary>
    /// Resyncs the variables with the database manually.
    /// Disables the timer so that the elapsed event cannot run during the update operation.
    /// </summary>
    public static void ResyncVariables()
    {
        _workerThread.Stop();

        DoWork(null, null);

        _workerThread.Start();
    }

    /// <summary>
    /// Stops updating the cached store from the database.
    /// </summary>
    public static void StopUpdating()
    {
        if (_workerThread != null)
        {
            _workerThread.Stop();
        }
    }

    /// <summary>
    /// Retrieves a boolean property from the cache or database
    /// </summary>
    /// <param name="key">The string key for the property</param>
    /// <param name="fallback">The value to return if the property cannot be found.</param>
    /// <param name="cacheFallback">Whether or not the fallback property should be cached.</param>
    /// <returns>A boolean value representing the property</returns>
    public static Property<bool> GetBool(string key, bool fallback = false, bool cacheFallback = true)
    {
        // first, check the cache. If the key exists in the cache, grab it regardless of its modified value
        // then, check the database. if the key exists in the database, grab it and cache it
        // finally, set it to a default of false.
        if (CachedBooleanSettings.ContainsKey(key))
        {
            return new Property<bool>(CachedBooleanSettings[key].Item, CachedBooleanSettings[key].Description);
        }

        var dbValue = DatabaseManager.ShardConfig.GetBool(key);

        var useFallback = dbValue?.Value == null;

        var value = dbValue?.Value ?? fallback;

        if (!useFallback || cacheFallback)
        {
            CachedBooleanSettings[key] = new ConfigurationEntry<bool>(useFallback, value, dbValue?.Description);
        }

        return new Property<bool>(value, dbValue?.Description);
    }

    /// <summary>
    /// Modifies a boolean value in the cache and marks it for being synced on the next cycle.
    /// </summary>
    /// <param name="key">The string key for the property</param>
    /// <param name="newVal">The value to replace the old value with</param>
    /// <returns>true if the property was modified, false if no property exists with the given key</returns>
    public static bool ModifyBool(string key, bool newVal)
    {
        if (!DefaultPropertyManager.DefaultBooleanProperties.ContainsKey(key))
        {
            return false;
        }

        if (CachedBooleanSettings.ContainsKey(key))
        {
            CachedBooleanSettings[key].Modify(newVal);
        }
        else
        {
            CachedBooleanSettings[key] = new ConfigurationEntry<bool>(
                true,
                newVal,
                DefaultPropertyManager.DefaultBooleanProperties[key].Description
            );
        }

        return true;
    }

    public static void ModifyBoolDescription(string key, string description)
    {
        if (CachedBooleanSettings.ContainsKey(key))
        {
            CachedBooleanSettings[key].ModifyDescription(description);
        }
        else
        {
            _log.Warning($"Attempted to modify {key} which did not exist in the BOOL cache.");
        }
    }

    /// <summary>
    /// Retreives an integer property from the cache or database
    /// </summary>
    /// <param name="key">The string key for the property</param>
    /// <param name="fallback">The value to return if the property cannot be found.</param>
    /// <param name="cacheFallback">Whether or not the fallback property should be cached</param>
    /// <returns>An integer value representing the property</returns>
    public static Property<long> GetLong(string key, long fallback = 0, bool cacheFallback = true)
    {
        if (CachedLongSettings.ContainsKey(key))
        {
            return new Property<long>(CachedLongSettings[key].Item, CachedLongSettings[key].Description);
        }

        var dbValue = DatabaseManager.ShardConfig.GetLong(key);

        var useFallback = dbValue?.Value == null;

        var value = dbValue?.Value ?? fallback;

        if (!useFallback || cacheFallback)
        {
            CachedLongSettings[key] = new ConfigurationEntry<long>(useFallback, value, dbValue?.Description);
        }

        return new Property<long>(value, dbValue?.Description);
    }

    /// <summary>
    /// Modifies an integer value in the cache and marks it for being synced on the next cycle.
    /// </summary>
    /// <param name="key">The string key for the property</param>
    /// <param name="newVal">The value to replace the old value with</param>
    /// <returns>true if the property was modified, false if no property exists with the given key</returns>
    public static bool ModifyLong(string key, long newVal)
    {
        if (!DefaultPropertyManager.DefaultLongProperties.ContainsKey(key))
        {
            return false;
        }

        if (CachedLongSettings.ContainsKey(key))
        {
            CachedLongSettings[key].Modify(newVal);
        }
        else
        {
            CachedLongSettings[key] = new ConfigurationEntry<long>(
                true,
                newVal,
                DefaultPropertyManager.DefaultLongProperties[key].Description
            );
        }

        return true;
    }

    public static void ModifyLongDescription(string key, string description)
    {
        if (CachedLongSettings.ContainsKey(key))
        {
            CachedLongSettings[key].ModifyDescription(description);
        }
        else
        {
            _log.Warning($"Attempted to modify {key} which did not exist in the LONG cache.");
        }
    }

    /// <summary>
    /// Retrieves a float property from the cache or database
    /// </summary>
    /// <param name="key">The string key for the property</param>
    /// <param name="fallback">The value to return if the property cannot be found.</param>
    /// <param name="cacheFallback">Whether or not the fallpack property should be cached</param>
    /// <returns>A float value representing the property</returns>
    public static Property<double> GetDouble(string key, double fallback = 0.0f, bool cacheFallback = true)
    {
        if (CachedDoubleSettings.ContainsKey(key))
        {
            return new Property<double>(CachedDoubleSettings[key].Item, CachedDoubleSettings[key].Description);
        }

        var dbValue = DatabaseManager.ShardConfig.GetDouble(key);

        var useFallback = dbValue?.Value == null;

        var value = dbValue?.Value ?? fallback;

        if (!useFallback || cacheFallback)
        {
            CachedDoubleSettings[key] = new ConfigurationEntry<double>(useFallback, value, dbValue?.Description);
        }

        return new Property<double>(value, dbValue?.Description);
    }

    /// <summary>
    /// Modifies a float value in the cache and marks it for being synced on the next cycle.
    /// </summary>
    /// <param name="key">The string key for the property</param>
    /// <param name="newVal">The value to replace the old value with</param>
    public static bool ModifyDouble(string key, double newVal, bool init = false)
    {
        if (!DefaultPropertyManager.DefaultDoubleProperties.ContainsKey(key))
        {
            return false;
        }

        if (CachedDoubleSettings.ContainsKey(key))
        {
            CachedDoubleSettings[key].Modify(newVal);
        }
        else
        {
            CachedDoubleSettings[key] = new ConfigurationEntry<double>(
                true,
                newVal,
                DefaultPropertyManager.DefaultDoubleProperties[key].Description
            );
        }

        if (!init)
        {
            switch (key)
            {
                case "cantrip_drop_rate":
                    CantripChance.ApplyNumCantripsMod();
                    break;
                case "minor_cantrip_drop_rate":
                case "major_cantrip_drop_rate":
                case "epic_cantrip_drop_rate":
                case "legendary_cantrip_drop_rate":
                    CantripChance.ApplyCantripLevelsMod();
                    break;
            }
        }
        return true;
    }

    public static void ModifyDoubleDescription(string key, string description)
    {
        if (CachedDoubleSettings.ContainsKey(key))
        {
            CachedDoubleSettings[key].ModifyDescription(description);
        }
        else
        {
            _log.Warning($"Attempted to modify the description of {key} which did not exist in the DOUBLE cache.");
        }
    }

    /// <summary>
    /// Retreives a string property from the cache or database
    /// </summary>
    /// <param name="key">The string key for the property</param>
    /// <param name="fallback">The value to return if the property cannot be found.</param>
    /// <param name="cacheFallback">Whether or not the fallback value will be cached.</param>
    /// <returns>A string value representing the property</returns>
    public static Property<string> GetString(string key, string fallback = "", bool cacheFallback = true)
    {
        if (CachedStringSettings.ContainsKey(key))
        {
            return new Property<string>(CachedStringSettings[key].Item, CachedStringSettings[key].Description);
        }

        var dbValue = DatabaseManager.ShardConfig.GetString(key);

        var useFallback = dbValue?.Value == null;

        var value = dbValue?.Value ?? fallback;

        if (!useFallback || cacheFallback)
        {
            CachedStringSettings[key] = new ConfigurationEntry<string>(useFallback, value, dbValue?.Description);
        }

        return new Property<string>(value, dbValue?.Description);
    }

    /// <summary>
    /// Modifies a string value in the cache and marks it for being synced on the next cycle
    /// </summary>
    /// <param name="key">The string key for the property</param>
    /// <param name="newVal">The value to replace the old value with</param>
    /// <returns>true if the property was modified, false if no property exists with the given key</returns>
    public static bool ModifyString(string key, string newVal)
    {
        if (!DefaultPropertyManager.DefaultStringProperties.ContainsKey(key))
        {
            return false;
        }

        if (CachedStringSettings.ContainsKey(key))
        {
            CachedStringSettings[key].Modify(newVal);
        }
        else
        {
            CachedStringSettings[key] = new ConfigurationEntry<string>(
                true,
                newVal,
                DefaultPropertyManager.DefaultStringProperties[key].Description
            );
        }

        return true;
    }

    public static void ModifyStringDescription(string key, string description)
    {
        if (CachedStringSettings.ContainsKey(key))
        {
            CachedStringSettings[key].ModifyDescription(description);
        }
        else
        {
            _log.Warning($"Attempted to modify {key} which did not exist in the STRING cache.");
        }
    }

    /// <summary>
    /// Writes all of the updated boolean values from the cache into the database.
    /// </summary>
    private static void WriteBoolToDB()
    {
        foreach (var i in CachedBooleanSettings.Where(r => r.Value.Modified))
        {
            // this probably should be upsert. This does 2 queries per modified datapoint.
            // perhaps run a transaction to queue all the queries at once.
            if (DatabaseManager.ShardConfig.BoolExists(i.Key))
            {
                DatabaseManager.ShardConfig.SaveBool(
                    new Database.Models.Shard.ConfigPropertiesBoolean
                    {
                        Key = i.Key,
                        Value = i.Value.Item,
                        Description = i.Value.Description
                    }
                );
            }
            else
            {
                DatabaseManager.ShardConfig.AddBool(i.Key, i.Value.Item, i.Value.Description);
            }
        }
    }

    /// <summary>
    /// Writes all of the updated integer values from the cache into the database.
    /// </summary>
    private static void WriteLongToDB()
    {
        foreach (var i in CachedLongSettings.Where(r => r.Value.Modified))
        {
            // todo: see boolean section for caveat in this approach
            if (DatabaseManager.ShardConfig.LongExists(i.Key))
            {
                DatabaseManager.ShardConfig.SaveLong(
                    new Database.Models.Shard.ConfigPropertiesLong
                    {
                        Key = i.Key,
                        Value = i.Value.Item,
                        Description = i.Value.Description
                    }
                );
            }
            else
            {
                DatabaseManager.ShardConfig.AddLong(i.Key, i.Value.Item, i.Value.Description);
            }
        }
    }

    /// <summary>
    /// Writes all of the updated float values from the cache into the database.
    /// </summary>
    private static void WriteDoubleToDB()
    {
        foreach (var i in CachedDoubleSettings.Where(r => r.Value.Modified))
        {
            // todo: see boolean section for caveat in this approach
            if (DatabaseManager.ShardConfig.DoubleExists(i.Key))
            {
                DatabaseManager.ShardConfig.SaveDouble(
                    new Database.Models.Shard.ConfigPropertiesDouble
                    {
                        Key = i.Key,
                        Value = i.Value.Item,
                        Description = i.Value.Description
                    }
                );
            }
            else
            {
                DatabaseManager.ShardConfig.AddDouble(i.Key, i.Value.Item, i.Value.Description);
            }
        }
    }

    /// <summary>
    /// Writes all of the updated string values from the cache into the database.
    /// </summary>
    private static void WriteStringToDB()
    {
        foreach (var i in CachedStringSettings.Where(r => r.Value.Modified))
        {
            // todo: see boolean section for caveat in this approach
            if (DatabaseManager.ShardConfig.StringExists(i.Key))
            {
                DatabaseManager.ShardConfig.SaveString(
                    new Database.Models.Shard.ConfigPropertiesString
                    {
                        Key = i.Key,
                        Value = i.Value.Item,
                        Description = i.Value.Description
                    }
                );
            }
            else
            {
                DatabaseManager.ShardConfig.AddString(i.Key, i.Value.Item, i.Value.Description);
            }
        }
    }

    private static void DoWork(Object source, ElapsedEventArgs e)
    {
        var startTime = DateTime.UtcNow;

        // first, check for variables updated on the server-side. Write those to the DB.
        // then, compare variables to DB and update from DB as necessary. (needs to minimize r/w)

        WriteBoolToDB();
        WriteLongToDB();
        WriteDoubleToDB();
        WriteStringToDB();

        // next, we need to fetch all of the variables from the DB and compare them quickly.
        LoadPropertiesFromDB();

        _log.Debug("PropertyManager DoWork took {Time:N0} ms", (DateTime.UtcNow - startTime).TotalMilliseconds);
    }

    public static string ListProperties()
    {
        var props = "Boolean properties:\n";
        foreach (var item in DefaultPropertyManager.DefaultBooleanProperties)
        {
            props += string.Format(
                "\t{0}: {1} (current is {2}, default is {3})\n",
                item.Key,
                item.Value.Description,
                GetBool(item.Key).Item,
                item.Value.Item
            );
        }

        props += "\nLong properties:\n";
        foreach (var item in DefaultPropertyManager.DefaultLongProperties)
        {
            props += string.Format(
                "\t{0}: {1} (current is {2}, default is {3})\n",
                item.Key,
                item.Value.Description,
                GetLong(item.Key).Item,
                item.Value.Item
            );
        }

        props += "\nDouble properties:\n";
        foreach (var item in DefaultPropertyManager.DefaultDoubleProperties)
        {
            props += string.Format(
                "\t{0}: {1} (current is {2}, default is {3})\n",
                item.Key,
                item.Value.Description,
                GetDouble(item.Key).Item,
                item.Value.Item
            );
        }

        props += "\nString properties:\n";
        foreach (var item in DefaultPropertyManager.DefaultStringProperties)
        {
            props += string.Format("\t{0}: {1} (default is hidden)\n", item.Key, item.Value.Description);
        }

        return props;
    }
}

public struct Property<T>
{
    public Property(T item, string description)
        : this()
    {
        Item = item;
        Description = description;
    }

    public T Item { get; }
    public string Description { get; }
}

class ConfigurationEntry<T>
{
    public bool Modified;
    public T Item;
    public string Description;

    public ConfigurationEntry(bool modified, T item)
    {
        Modified = modified;
        Item = item;
    }

    public ConfigurationEntry(bool modified, T item, string description)
    {
        Modified = modified;
        Item = item;
        Description = description;
    }

    public void Modify(T item)
    {
        Item = item;
        Modified = true;
    }

    public void ModifyDescription(string description)
    {
        Description = description;
        Modified = true;
    }

    public override string ToString()
    {
        return Item + " " + Modified;
    }
}

public static class DefaultPropertyManager
{
    private static ReadOnlyDictionary<A, V> DictOf<A, V>()
    {
        return new ReadOnlyDictionary<A, V>(new Dictionary<A, V>());
    }

    private static ReadOnlyDictionary<A, V> DictOf<A, V>(params (A, V)[] pairs)
    {
        return new ReadOnlyDictionary<A, V>(pairs.ToDictionary(tup => tup.Item1, tup => tup.Item2));
    }

    public static void LoadDefaultProperties()
    {
        // Place any default properties to load in here

        //bool
        foreach (var item in DefaultBooleanProperties)
        {
            PropertyManager.ModifyBool(item.Key, item.Value.Item);
        }

        //float
        foreach (var item in DefaultDoubleProperties)
        {
            PropertyManager.ModifyDouble(item.Key, item.Value.Item, true);
        }

        //int
        foreach (var item in DefaultLongProperties)
        {
            PropertyManager.ModifyLong(item.Key, item.Value.Item);
        }

        //string
        foreach (var item in DefaultStringProperties)
        {
            PropertyManager.ModifyString(item.Key, item.Value.Item);
        }

        // Default overrides
        PropertyManager.ModifyBool("item_dispel", true);
        PropertyManager.ModifyBool("vendor_shop_uses_generator", true);
        PropertyManager.ModifyBool("allow_xp_at_max_level", true);
        PropertyManager.ModifyBool("increase_minimum_encounter_spawn_density", true);
        PropertyManager.ModifyBool("show_dot_messages", true);
        PropertyManager.ModifyBool("spell_projectile_ethereal", true);
        PropertyManager.ModifyBool("show_ammo_buff", true);

        PropertyManager.ModifyBool("show_dat_warning", false);
        PropertyManager.ModifyBool("show_mana_conv_bonus_0", false);

        PropertyManager.ModifyLong("max_level", 126);
        PropertyManager.ModifyLong("fellowship_even_share_level", 50);

        PropertyManager.ModifyLong("market_listing_max_price", 1_000_000_000);

        PropertyManager.ModifyDouble("vendor_unique_rot_time", 1800);

        PropertyManager.ModifyBool("log_market_guid_suppression", false);
    }

    // ==================================================================================
    // To change these values for the server,
    // please use the /modifybool, /modifylong, /modifydouble, and /modifystring commands
    // ==================================================================================

    public static readonly ReadOnlyDictionary<string, Property<bool>> DefaultBooleanProperties = DictOf(
        ("log_market_guid_suppression", new Property<bool>(false, "If enabled, logs warnings when dynamic GUID recycling is suppressed for active market escrow objects")),
        ("account_login_boots_in_use", new Property<bool>(true, "if FALSE, oldest connection to account is not booted when new connection occurs")),
        ("advanced_combat_pets", new Property<bool>(false, "(non-retail function) If enabled, Combat Pets can cast spells")),
        ("advocate_fane_auto_bestow", new Property<bool>(false, "If enabled, Advocate Fane will automatically bestow new advocates to advocate_fane_auto_bestow_level")),
        ("aetheria_heal_color", new Property<bool>(false, "If enabled, changes the aetheria healing over time messages from the default retail red color to green")),
        ("allow_combat_mode_crafting", new Property<bool>(false, "If enabled, allows players to do crafting (recipes) from all stances. Forces players to NonCombat first, then continues to recipe action.")),
        ("allow_door_hold", new Property<bool>(true, "enables retail behavior where standing on a door while it is closing keeps the door as ethereal until it is free from collisions, effectively holding the door open for other players")),
        ("allow_fast_chug", new Property<bool>(true, "enables retail behavior where a player can consume food and drink faster than normal by breaking animation")),
        ("allow_highres_dat", new Property<bool>(false, "enables client to use highres dat for graphics")),
        ("allow_jump_loot", new Property<bool>(true, "enables retail behavior where a player can quickly loot items while jumping, bypassing the 'crouch down' animation")),
        ("allow_negative_dispel_resist", new Property<bool>(true, "enables retail behavior where #-# negative dispels can be resisted")),
        ("allow_negative_rating_curve", new Property<bool>(true, "enables retail behavior where negative DRR from void dots didn't switch to the reverse rating formula, resulting in a possibly unintended curve that quickly ramps up as -rating goes down, eventually approaching infinity / divide by 0 for -100 rating. less than -100 rating would produce negative numbers.")),
        ("allow_pkl_bump", new Property<bool>(true, "enables retail behavior where /pkl checks for entry collisions, bumping the player position over if standing on another PKLite. This effectively enables /pkl door skipping from retail")),
        ("allow_summoning_killtask_multicredit", new Property<bool>(true, "enables retail behavior where a summoner can get multiple killtask credits from a monster")),
        ("anti_blink_debug", new Property<bool>(false, "(non-retail function) If enabled, logs every anti-blink door check, including the ones that pass. Very noisy - for tuning anti_blink_door_width and anti_blink_z_height_limit only")),
        ("anti_blink_door_detection", new Property<bool>(false, "(non-retail function) If enabled, rejects player movement whose path crosses a closed, non-ethereal door, rubber-bands the player back to their last valid position, and records the attempt on the audit channel. Counters client plugins that delete a door from the client's own world and walk through it. Cloaked players are exempt")),
        ("arena_block_same_ip", new Property<bool>(true, "(non-retail function) If enabled, the arena queue never pairs two players who are connected from the same IP address, and a challenge between two such players doesn't change their arena ratings")),
        ("arena_dueling_enabled", new Property<bool>(true, "(non-retail function) If enabled, players can duel each other in the arena with /arena, each duel in an instance of its own of a map from arenas.json. Turning it off turns off the whole arena at once: the queue is emptied, every duel going on is called off and its fighters are taken home, and nobody can queue or challenge until it is turned on again")),
        ("arena_spectating_enabled", new Property<bool>(true, "(non-retail function) If enabled, players can watch duels in the arena with /arena watch, and a fighter who is defeated in a fellowship duel watches the rest of it. Turning it off takes nobody out who is watching already")),
        ("arena_rated_challenges", new Property<bool>(true, "(non-retail function) If enabled, duels that come from /arena challenge change the fighters' arena ratings. Duels from the queue always do")),
        ("assess_creature_mod", new Property<bool>(false, "(non-retail function) If enabled, re-enables former skill formula, when assess creature skill is not trained or spec'ed")),
        ("attribute_augmentation_safety_cap", new Property<bool>(true, "if TRUE players are not able to use attribute augmentations if the innate value of the target attribute is >= 96. All normal restrictions to these augmentations still apply.")),
        ("chat_disable_general", new Property<bool>(false, "disable general global chat channel")),
        ("chat_disable_lfg", new Property<bool>(false, "disable lfg global chat channel")),
        ("chat_disable_olthoi", new Property<bool>(false, "disable olthoi global chat channel")),
        ("chat_disable_roleplay", new Property<bool>(false, "disable roleplay global chat channel")),
        ("chat_disable_trade", new Property<bool>(false, "disable trade global chat channel")),
        ("chat_echo_only", new Property<bool>(false, "global chat returns to sender only")),
        ("chat_echo_reject", new Property<bool>(false, "global chat returns to sender on reject")),
        ("chat_inform_reject", new Property<bool>(true, "global chat informs sender on reason for reject")),
        ("chat_log_abuse", new Property<bool>(true, "log abuse chat")),
        ("chat_log_admin", new Property<bool>(true, "log admin chat")),
        ("chat_log_advocate", new Property<bool>(true, "log advocate chat")),
        ("chat_log_allegiance", new Property<bool>(true, "log allegiance chat")),
        ("chat_log_audit", new Property<bool>(true, "log audit chat")),
        ("chat_log_debug", new Property<bool>(true, "log debug chat")),
        ("chat_log_fellow", new Property<bool>(true, "log fellow chat")),
        ("chat_log_general", new Property<bool>(true, "log general chat")),
        ("chat_log_global", new Property<bool>(true, "log global broadcasts")),
        ("chat_log_help", new Property<bool>(true, "log help chat")),
        ("chat_log_lfg", new Property<bool>(true, "log LFG chat")),
        ("chat_log_local", new Property<bool>(true, "log local chat, emotes and soul emotes")),
        ("chat_log_olthoi", new Property<bool>(true, "log olthoi chat")),
        ("chat_log_qa", new Property<bool>(true, "log QA chat")),
        ("chat_log_roleplay", new Property<bool>(true, "log roleplay chat")),
        ("chat_log_sentinel", new Property<bool>(true, "log sentinel chat")),
        ("chat_log_society", new Property<bool>(true, "log society chat")),
        ("chat_log_trade", new Property<bool>(true, "log trade chat")),
        ("chat_log_tell", new Property<bool>(true, "log tells between players, and tells to NPCs")),
        ("chat_log_townchans", new Property<bool>(true, "log advocate town chat")),
        ("chat_requires_account_15days", new Property<bool>(false, "global chat privileges requires accounts to be 15 days or older")),
        ("chess_enabled", new Property<bool>(true, "if FALSE then chess will be disabled")),
        ("client_movement_formula", new Property<bool>(false, "If enabled, server uses DoMotion/StopMotion self-client movement methods instead of apply_raw_movement")),
        ("container_opener_name", new Property<bool>(false, "If enabled, when a player tries to open a container that is already in use by someone else, replaces 'someone else' in the message with the actual name of the player")),
        ("corpse_decay_tick_logging", new Property<bool>(false, "If ENABLED then player corpse ticks will be logged")),
        ("corpse_destroy_pyreals", new Property<bool>(true, "If FALSE then pyreals will not be completely destroyed on player death")),
        ("craft_exact_msg", new Property<bool>(false, "If TRUE, and player has crafting chance of success dialog enabled, shows them an additional message in their chat window with exact %")),
        ("creature_name_check", new Property<bool>(true, "if enabled, creature names in world database restricts player names during character creation")),
        ("creatures_drop_createlist_wield", new Property<bool>(false, "If FALSE then Wielded items in CreateList will not drop. Retail defaulted to TRUE but there are currently data errors")),
        ("equipmentsetid_enabled", new Property<bool>(true, "enable this to allow adding EquipmentSetIDs to loot armor")),
        ("equipmentsetid_name_decoration", new Property<bool>(false, "enable this to add the EquipmentSet name to loot armor name")),
        ("fastbuff", new Property<bool>(true, "If TRUE, enables the fast buffing trick from retail.")),
        ("fellow_busy_no_recruit", new Property<bool>(true, "if FALSE, fellows can be recruited while they are busy, different from retail")),
        ("fellow_kt_killer", new Property<bool>(true, "if FALSE, fellowship kill tasks will share with the fellowship, even if the killer doesn't have the quest")),
        ("fellow_kt_landblock", new Property<bool>(false, "if TRUE, fellowship kill tasks will share with landblock range (192 distance radius, or entire dungeon)")),
        ("fellow_quest_bonus", new Property<bool>(false, "if TRUE, applies EvenShare formula to fellowship quest reward XP (300% max bonus, defaults to false in retail)")),
        ("fix_chest_missing_inventory_window", new Property<bool>(false, "Very non-standard fix. This fixes an acclient bug where unlocking a chest, and then quickly opening it before the client has received the Locked=false update from server can result in the chest opening, but with the chest inventory window not displaying. Bug has a higher chance of appearing with more network latency.")),
        ("gateway_ties_summonable", new Property<bool>(true, "if disabled, players cannot summon ties from gateways. defaults to enabled, as in retail")),
        ("gearknight_core_plating", new Property<bool>(true, "if disabled, Gear Knight players are not required to use core plating devices for armor and clothing. defaults to enabled, as in retail")),
        ("house_15day_account", new Property<bool>(true, "if disabled, houses can be purchased with accounts created less than 15 days old")),
        ("house_30day_cooldown", new Property<bool>(true, "if disabled, houses can be purchased without waiting 30 days between each purchase")),
        ("house_hook_limit", new Property<bool>(true, "if disabled, house hook limits are ignored")),
        ("house_hookgroup_limit", new Property<bool>(true, "if disabled, house hook group limits are ignored")),
        ("house_per_char", new Property<bool>(false, "if TRUE, allows 1 house per char instead of 1 house per account")),
        ("house_purchase_requirements", new Property<bool>(true, "if disabled, requirements to purchase/rent house are not checked")),
        ("house_rent_enabled", new Property<bool>(true, "If FALSE then rent is not required")),
        ("iou_trades", new Property<bool>(false, "(non-retail function) If enabled, IOUs can be traded for objects that are missing in DB but added/restored later on")),
        ("item_dispel", new Property<bool>(false, "if enabled, allows players to dispel items. defaults to end of retail, where item dispels could only target creatures")),
        ("legacy_loot_system", new Property<bool>(false, "use the previous iteration of the ace lootgen system")),
        ("lfg_matching_enabled", new Property<bool>(true, "(non-retail function) If enabled, /lfgroup and /lfmore find groups for players and players for fellowships, see daralet-design/systems/lfg.md. Turning it off drops everything that was waiting, and they then say it is off")),
        ("lifestone_broadcast_death", new Property<bool>(true, "if true, player deaths are additionally broadcast to other players standing near the destination lifestone")),
        ("loot_quality_mod", new Property<bool>(true, "if FALSE then the loot quality modifier of a Death Treasure profile does not affect loot generation")),
        ("npc_hairstyle_fullrange", new Property<bool>(false, "if TRUE, allows generated creatures to use full range of hairstyles. Retail only allowed first nine (0-8) out of 51")),
        ("offline_xp_passup_limit", new Property<bool>(true, "if FALSE, allows unlimited xp to passup to offline characters in allegiances")),
        ("olthoi_play_disabled", new Property<bool>(false, "if false, allows players to create and play as olthoi characters")),
        ("override_encounter_spawn_rates", new Property<bool>(false, "if enabled, landblock encounter spawns are overidden by double properties below.")),
        ("permit_corpse_all", new Property<bool>(false, "If TRUE, /permit grants permittees access to all corpses of the permitter. Defaults to FALSE as per retail, where /permit only grants access to 1 locked corpse")),
        ("persist_movement", new Property<bool>(false, "If TRUE, persists autonomous movements such as turns and sidesteps through non-autonomous server actions. Retail didn't appear to do this, but some players may prefer this.")),
        ("pet_stow_replace", new Property<bool>(false, "pet stowing for different pet devices becomes a stow and replace. defaults to retail value of false")),
        ("player_config_command", new Property<bool>(false, "If enabled, players can use /config to change their settings via text commands")),
        ("player_receive_immediate_save", new Property<bool>(false, "if enabled, when the player receives items from an NPC, they will be saved immediately")),
        ("pk_server", new Property<bool>(false, "set this to TRUE for darktide servers")),
        ("pk_server_safe_training_academy", new Property<bool>(false, "set this to TRUE to disable pk fighting in training academy and time to exit starter town safely")),
        ("pkl_server", new Property<bool>(false, "set this to TRUE for pink servers")),
        ("quest_info_enabled", new Property<bool>(false, "toggles the /myquests player command")),
        ("rares_real_time", new Property<bool>(true, "allow for second chance roll based on an rng seeded timestamp for a rare on rare eligible kills that do not generate a rare, rares_max_seconds_between defines maximum seconds before second chance kicks in")),
        ("rares_real_time_v2", new Property<bool>(false, "chances for a rare to be generated on rare eligible kills are modified by the last time one was found per each player, rares_max_days_between defines maximum days before guaranteed rare generation")),
        ("runrate_add_hooks", new Property<bool>(false, "if TRUE, adds some runrate hooks that were missing from retail (exhaustion done, raise skill/attribute")),
        ("reportbug_enabled", new Property<bool>(false, "toggles the /reportbug player command")),
        ("require_spell_comps", new Property<bool>(true, "if FALSE, spell components are no longer required to be in inventory to cast spells. defaults to enabled, as in retail")),
        ("safe_spell_comps", new Property<bool>(false, "if TRUE, disables spell component burning for everyone")),
        ("salvage_handle_overages", new Property<bool>(false, "in retail, if 2 salvage bags were combined beyond 100 structure, the overages would be lost")),
        ("show_ammo_buff", new Property<bool>(true, "shows active enchantments such as blood drinker on equipped missile ammo during appraisal")),
        ("show_aura_buff", new Property<bool>(false, "shows active aura enchantments on wielded items during appraisal")),
        ("show_dat_warning", new Property<bool>(false, "if TRUE, will alert player (dat_warning_msg) when client attempts to download from server and boot them from game, disabled by default")),
        ("show_dot_messages", new Property<bool>(false, "enabled, shows combat messages for DoT damage ticks. defaults to disabled, as in retail")),
        ("show_first_login_gift", new Property<bool>(false, "if TRUE, will show on first login that the player earned bonus item (Blackmoor's Favor and/or Asheron's Benediction), disabled by default because msg is kind of odd on an emulator")),
        ("show_mana_conv_bonus_0", new Property<bool>(true, "if disabled, only shows mana conversion bonus if not zero, during appraisal of casting items")),
        ("smite_uses_takedamage", new Property<bool>(false, "if enabled, smite applies damage via TakeDamage")),
        ("spellcast_recoil_queue", new Property<bool>(false, "if true, players can queue the next spell to cast during recoil animation")),
        ("spell_projectile_ethereal", new Property<bool>(true, "broadcasts all spell projectiles as ethereal to clients only, and manually send stop velocity on collision. can fix various issues with client missing target id.")),
        ("starter_academy_instances", new Property<bool>(true, "if true, every player who logs in inside a training academy, which includes every new character, gets an instance of it of their own instead of sharing the one in the persistent world. It only affects logins: turning it off does not move anyone who is in an academy instance.")),
        ("suicide_instant_death", new Property<bool>(false, "if enabled, @die command kills player instantly. defaults to disabled, as in retail")),
        ("taboo_table", new Property<bool>(true, "if enabled, taboo table restricts player names during character creation")),
        ("tailoring_intermediate_uieffects", new Property<bool>(false, "If true, tailoring intermediate icons retain the magical/elemental highlight of the original item")),
        ("direlands_enabled", new Property<bool>(false, "(non-retail function) If enabled, the Direlands expansion is open: the Prismatic Guardians on the landbridges are gone, and what came with it in Osteth is there (key dungeons, menhir ring guards and bonuses, the red sigil slot quest). If disabled, players see the world as it was before. Read when the server starts, so a change needs a restart.")),
        ("town_events_enabled", new Property<bool>(false, "(non-retail function) If enabled, players questing and hunting around a town stir up unrest there, and once a town's unrest passes its threshold the town may come under attack (TownEventManager). Turning it off starts no new attacks; @townevent start still does, for testing")),
        ("trajectory_alt_solver", new Property<bool>(false, "use the alternate trajectory solver for missiles and spell projectiles")),
        ("universal_masteries", new Property<bool>(true, "if TRUE, matches end of retail masteries - players wielding almost any weapon get +5 DR, except if the weapon \"seems tough to master\". " +
                                                         "" + "if FALSE, players start with mastery of 1 melee and 1 ranged weapon type based on heritage, and can later re-select these 2 masteries")),
        ("use_generator_rotation_offset", new Property<bool>(true, "enables or disables using the generator's current rotation when offseting relative positions")),
        ("use_portal_max_level_requirement", new Property<bool>(true, "disable this to ignore the max level restriction on portals")),
        ("use_turbine_chat", new Property<bool>(true, "enables or disables global chat channels (General, LFG, Roleplay, Trade, Olthoi, Society, Allegience)")),
        ("use_wield_requirements", new Property<bool>(true, "disable this to bypass wield requirements. mostly for dev debugging")),
        ("version_info_enabled", new Property<bool>(false, "toggles the /aceversion player command")),
        ("vendor_shop_uses_generator", new Property<bool>(false, "enables or disables vendors using generator system in addition to createlist to create artificial scarcity")),
        ("world_closed", new Property<bool>(false, "enable this to startup world as a closed to players world")),
        ("allow_xp_at_max_level", new Property<bool>(false, "enable this to allow players to continue earning xp after reaching max level")),
        ("block_vpn_connections", new Property<bool>(false, "enable this to block user sessions from IPs identified as VPN proxies")),
        ("increase_minimum_encounter_spawn_density", new Property<bool>(true, "enable this to increase the density of random encounters that spawn in low density landblocks")),
        ("command_who_enabled", new Property<bool>(true, "disable this to prevent players from listing online players in their allegiance")),

        ("road_speed_buff", new Property<bool>(true, "if TRUE, players receive a run speed buff while travelling on wilderness roads")),

        ("olthoi_muster", new Property<bool>(true, "(non-retail function) if TRUE, the OlthoiMuster event is on while all three Olthoi North camps are Well-supplied")),
        ("olthoi_assault", new Property<bool>(true, "(non-retail function) if TRUE, the Fists assault Olthoi North at the top of every hour while all three camps are Greatly supplied. Needs its events and creatures")),
        ("frigid_damage", new Property<bool>(true, "if TRUE, players standing on snow terrain above elevation 200 take Frigid damage each heartbeat")),

        ("ps_global", new Property<bool>(true, "(non-retail function) if TRUE, portal storms happen in resonance zones that have them. FALSE stops every one")),
        ("esper_firestorm", new Property<bool>(true, "(non-retail function) if TRUE, fighting in the Esper Mountains wakes Mount Esper in time, and a Firestorm rises (EsperFirestorm). Needs the EsperThaw event")),
        ("frigid_pay_by_place", new Property<bool>(true, "(non-retail function) if TRUE, the height bonus of creatures in the cold pays for the lower of where the creature spawned and where the player stood when they hurt it. Warmth counts as no height")),
        ("frigid_shrouded_scaling", new Property<bool>(false, "(non-retail function) if TRUE, the frigid air takes the same share of health from a Shrouded player as it would at level 50. See frigid_damage")),
        ("olthoi_supply_adaptive", new Property<bool>(false, "(non-retail function) if TRUE, donations to an Olthoi North camp are worth more when it gets few and less when it gets many. The averages are kept either way")),
        ("sz_global", new Property<bool>(true, "(non-retail function) if TRUE, shroud zones are active in resonance zones that have them. FALSE turns every one off")),
        ("use_cloak_proc_custom_scale", new Property<bool>(false, "if TRUE, cloaks proc at the rates cloak_cooldown_seconds, cloak_max_proc_base, cloak_min_proc_base and cloak_max_proc_damage_percentage set, instead of ACE's own formula (5 second cooldown, 25% top chance, 15% for -200 cloaks). This affects cloaks with any proc, including -200")),

        ("rested_xp", new Property<bool>(true, "(non-retail function) if TRUE, players build up rested experience while logged out, or in a town out of combat mode, and their kills earn rested_xp_bonus more experience until it's used up (/rested). Turning it off stops both, and keeps what each player has")),

        ("debug_threat_system", new Property<bool>(false, "enable this to see threat system console logging")),
        ("debug_crafting_system", new Property<bool>(false, "enable this to see crafting system console logging")),
        ("debug_loot_quality_system", new Property<bool>(false, "enable this to see loot quality system console logging")),
        ("debug_level_scaling_system", new Property<bool>(false, "enable this to see level scaling system console logging")),
        ("debug_stabilization", new Property<bool>(false, "enable this to see stabilization system console logging")),
        ("log_spell_damage", new Property<bool>(false, "(non-retail function) enable this to write an info log line for each spell projectile and harm hit that involves a player, with every damage modifier, the target's ward, the resist roll, both sides' level and WCID, and the health it took. Narrow it to some characters with log_spell_damage_players")),
        ("banking_system_logging", new Property<bool>(true, "enable this to see banking system console logging")),
        ("bank_pack_expansion", new Property<bool>(true, "plain packs and Trophy Packs hold bank_pack_expansion_capacity items while they are in the bank, and go back to their own size when taken out (which is refused while they hold more than that). Turning this off shrinks them back, as far as their contents allow, the next time the bank is opened")),
        ("bypass_crafting_checks", new Property<bool>(false, "enable this to allow players to succeed at crafting recipes without needing the skill.")),
        ("create_corpse_on_player_death", new Property<bool>(true, "disable this to prevent players from creating a corpse on death.")),
        ("pop_show_current", new Property<bool>(true, "")),
        ("pop_show_24_hours", new Property<bool>(true, "")),
        ("pop_show_7_days", new Property<bool>(true, "")),
        ("pop_show_30_days", new Property<bool>(true, "")));


    public static readonly ReadOnlyDictionary<string, Property<long>> DefaultLongProperties = DictOf(
        ("arena_accept_seconds", new Property<long>(20, "(non-retail function) how many seconds players have to say yes to a duel in the arena (at least 5)")),
        ("arena_countdown_seconds", new Property<long>(10, "(non-retail function) how many seconds fighters have in the arena before a duel begins, in which nobody can be harmed (at least 3)")),
        ("arena_dueling_minimum_level", new Property<long>(10, "(non-retail function) the lowest level a player can be to duel in the arena: to queue, to challenge, and to be challenged. Never below 10, the lowest level fighters can be scaled to")),
        ("arena_elo_k", new Property<long>(50, "(non-retail function) the K-factor of arena ratings: the most points a rated duel can be worth")),
        ("arena_queue_level_band", new Property<long>(0, "(non-retail function) how many levels apart the arena queue lets two players be, for players who don't ask for a band of their own with /arena queue <levels>. 0 for any level")),
        ("arena_time_limit_minutes", new Property<long>(20, "(non-retail function) how many minutes a duel in the arena lasts at most. A duel that runs out of time is a draw")),
        ("found_recipe_quality_tier_step", new Property<long>(10, "(non-retail function) How much lower a dropped found recipe's best quality is for each tier below 7: its quality is (100 - step * (7 - tier)) times a squared roll, so with 10 a tier 0 drop is at most 30 and a tier 7 drop up to 100. 0 for no ceiling")),
        ("bank_pack_expansion_capacity", new Property<long>(100, "how many items a plain pack or Trophy Pack holds while it is in the bank, when bank_pack_expansion is on (at most 255; a pack's capacity is one byte)")),
        ("char_delete_time", new Property<long>(3600, "the amount of time in seconds a deleted character can be restored")),
        ("chat_requires_account_time_seconds", new Property<long>(0,"the amount of time in seconds an account is required to have existed for for global chat privileges")),
        ("chat_requires_player_age", new Property<long>(0, "the amount of time in seconds a player is required to have played for global chat privileges")),
        ("fellow_locked_rejoin_seconds", new Property<long>(600, "how many seconds someone who left a locked fellowship can still be recruited back into it, and how long someone who logged out of one is put back into it when they log in again")),
        ("chat_requires_player_level", new Property<long>(0, "the level a player is required to have for global chat privileges")),
        ("corpse_spam_limit", new Property<long>(15, "the number of corpses a player is allowed to leave on a landblock at one time")),
        ("ddd_max_unacked_packets", new Property<long>(256, "(non-retail function) how many packets the server lets a client fall behind on acknowledging before it holds back further DAT patch files. Lower if patching stalls, raise if it is slow")),
        ("default_subscription_level", new Property<long>(1, "retail defaults to 1, 1 = standard subscription (same as 2 and 3), 4 grants ToD pre-order bonus item Asheron's Benediction")),
        ("fellowship_even_share_level", new Property<long>(50, "level when fellowship XP sharing is no longer restricted")),
        ("lfg_post_any_interval_seconds", new Property<long>(60, "(non-retail function) how often a player's /lfgroup and /lfmore lines can be posted in the LFG channel at all, in seconds (0 for every time), whatever they're for. Their lfg or lfm still changes every time; only the line waits")),
        ("lfg_post_interval_seconds", new Property<long>(300, "(non-retail function) how often a player's /lfgroup or /lfmore line for the same thing (the same activity, as lfg or as lfm) can be posted in the LFG channel, in seconds (0 for every time). A different one only waits lfg_post_any_interval_seconds. Their lfg or lfm still changes every time; only the line waits")),
        ("mansion_min_rank", new Property<long>(6, "overrides the default allegiance rank required to own a mansion")),
        ("max_chars_per_account", new Property<long>(11, "retail defaults to 11, client supports up to 20")),
        ("pk_timer", new Property<long>(20, "the number of seconds where a player cannot perform certain actions (ie. teleporting) after becoming involved in a PK battle")),
        ("player_save_interval", new Property<long>(300, "the number of seconds between automatic player saves")),
        ("playerui_hello_interval_ms", new Property<long>(2000, "(non-retail function) how many milliseconds a player must wait between two @playerui hello requests (the Daralet plugin asks every 3 seconds until it's answered). Sooner gets no answer. 0 for no limit")),
        ("playerui_request_burst", new Property<long>(20, "(non-retail function) how many @playerui requests of any kind a player can send at once, before playerui_requests_per_second slows them down")),
        ("playerui_request_interval_ms", new Property<long>(400, "(non-retail function) how many milliseconds a player must wait between two @playerui requests of the same kind (the Daralet plugin waits at least 500). Sooner gets no answer. 0 for no limit")),
        ("playerui_requests_per_second", new Property<long>(10, "(non-retail function) how many @playerui requests of every kind together a player can send each second, over time (the Daralet plugin sends about 6 at most). More get no answer. 0 for no limit")),
        ("rares_max_days_between", new Property<long>(45, "for rares_real_time_v2: the maximum number of days a player can go before a rare is generated on rare eligible creature kills")),
        ("rares_max_seconds_between", new Property<long>(5256000, "for rares_real_time: the maximum number of seconds a player can go before a second chance at a rare is allowed on rare eligible creature kills that did not generate a rare")),
        ("summoning_killtask_multicredit_cap", new Property<long>(2, "if allow_summoning_killtask_multicredit is enabled, the maximum # of killtask credits a player can receive from 1 kill")),
        ("teleport_visibility_fix", new Property<long>(0, "Fixes some possible issues with invisible players and mobs. 0 = default / disabled, 1 = players only, 2 = creatures, 3 = all world objects")),
        ("two_handed_hit_frame", new Property<long>(0, "(non-retail function) two-handed swings play two strikes but deal one hit. 0 = the hit lands on the first strike, 1 = the hit lands on the last strike")),
        ("instance_empty_timeout_minutes", new Property<long>(15, "How long an instance stays open after the last player has left it, in minutes. When it runs out, the instance and everything in it is deleted.")),
        ("rested_xp_end_level", new Property<long>(50, "(non-retail function) the level a character stops building up rested experience at: from it on nothing more builds up, though what they have still spends. 0 for no end. See rested_xp")),
        ("rested_xp_min_level", new Property<long>(10, "(non-retail function) the level a character starts building up rested experience at: below it nothing builds up, in town or logged out, so new characters bank none. See rested_xp")),
        ("max_level", new Property<long>(275, "Set the max character level.")),
        ("olthoi_assault_front_kills", new Property<long>(60, "(non-retail function) the most kills a front of the Olthoi North Assault needs. See olthoi_assault_kills_per_player")),
        ("olthoi_assault_kills_per_player", new Property<long>(15, "(non-retail function) kills that win a front of the Olthoi North Assault, for each player with at least one kill on it, up to olthoi_assault_front_kills")),
        ("olthoi_assault_front_minutes", new Property<long>(15, "(non-retail function) minutes to win the fronts of the Olthoi North Assault")),
        ("olthoi_assault_guard_minutes", new Property<long>(15, "(non-retail function) minutes to kill the Matron Guards of the Olthoi North Assault")),
        ("olthoi_assault_rout_minutes", new Property<long>(30, "(non-retail function) minutes the rout lasts after a won Olthoi North Assault")),
        ("olthoi_assault_spell", new Property<long>(0, "(non-retail function) the spell everyone with credit gets for a won Olthoi North Assault. 0 for none")),
        ("shrouded_region_free_level", new Property<long>(50, "(non-retail function) the highest level that is not Shrouded in a Shrouded region. See shrouded_regions")),
        ("esper_fire_01_minutes", new Property<long>(0, "(non-retail function) minutes until fire 1 of the Esper Mountains goes out. Its event, EsperFire01Lit, follows it. Kept by the server")),
        ("esper_fire_02_minutes", new Property<long>(0, "(non-retail function) minutes until fire 2 of the Esper Mountains goes out. Its event, EsperFire02Lit, follows it. Kept by the server")),
        ("esper_fire_03_minutes", new Property<long>(0, "(non-retail function) minutes until fire 3 of the Esper Mountains goes out. Its event, EsperFire03Lit, follows it. Kept by the server")),
        ("esper_fire_04_minutes", new Property<long>(0, "(non-retail function) minutes until fire 4 of the Esper Mountains goes out. Its event, EsperFire04Lit, follows it. Kept by the server")),
        ("esper_fire_05_minutes", new Property<long>(0, "(non-retail function) minutes until fire 5 of the Esper Mountains goes out. Its event, EsperFire05Lit, follows it. Kept by the server")),
        ("esper_fire_06_minutes", new Property<long>(0, "(non-retail function) minutes until fire 6 of the Esper Mountains goes out. Its event, EsperFire06Lit, follows it. Kept by the server")),
        ("esper_fire_07_minutes", new Property<long>(0, "(non-retail function) minutes until fire 7 of the Esper Mountains goes out. Its event, EsperFire07Lit, follows it. Kept by the server")),
        ("esper_fire_08_minutes", new Property<long>(0, "(non-retail function) minutes until fire 8 of the Esper Mountains goes out. Its event, EsperFire08Lit, follows it. Kept by the server")),
        ("esper_fire_09_minutes", new Property<long>(0, "(non-retail function) minutes until fire 9 of the Esper Mountains goes out. Its event, EsperFire09Lit, follows it. Kept by the server")),
        ("esper_fire_10_minutes", new Property<long>(0, "(non-retail function) minutes until fire 10 of the Esper Mountains goes out. Its event, EsperFire10Lit, follows it. Kept by the server")),
        ("esper_fire_11_minutes", new Property<long>(0, "(non-retail function) minutes until fire 11 of the Esper Mountains goes out. Its event, EsperFire11Lit, follows it. Kept by the server")),
        ("esper_fire_12_minutes", new Property<long>(0, "(non-retail function) minutes until fire 12 of the Esper Mountains goes out. Its event, EsperFire12Lit, follows it. Kept by the server")),
        ("esper_fire_13_minutes", new Property<long>(0, "(non-retail function) minutes until fire 13 of the Esper Mountains goes out. Its event, EsperFire13Lit, follows it. Kept by the server")),
        ("esper_fire_14_minutes", new Property<long>(0, "(non-retail function) minutes until fire 14 of the Esper Mountains goes out. Its event, EsperFire14Lit, follows it. Kept by the server")),
        ("esper_frostbite_max_stacks", new Property<long>(100, "(non-retail function) the most stacks of Frostbite a player can have, at any height")),
        ("esper_frostbite_spell", new Property<long>(6862, "(non-retail function) the spell of the Esper Mountains' Frostbite, which builds up in the cold. 0 for no Frostbite")),
        ("esper_firestorm_defence_minutes", new Property<long>(15, "(non-retail function) minutes to hold the fires of the Esper Mountains before the Firestorm rises")),
        ("esper_firestorm_minutes", new Property<long>(30, "(non-retail function) minutes to kill the Firestorm of Mount Esper")),
        ("esper_firestorm_rests_until", new Property<long>(0, "(non-retail function) when points toward the next Firestorm of Mount Esper count again, in unix time. Kept by the server")),
        ("esper_firestorm_strength", new Property<long>(0, "(non-retail function) how strong the last Firestorm of Mount Esper rose, 1 to 3. Kept by the server")),
        ("esper_thaw_held", new Property<long>(0, "(non-retail function) fires held for the last Firestorm of Mount Esper. Each one adds one. Kept by the server and content")),
        ("esper_thawed_minutes", new Property<long>(0, "(non-retail function) minutes the Esper Mountains stay warm: half the cold, and every fire burns. Content sets it, and the EsperThawed event follows it. Kept by the server")),
        ("esper_whiteout_at", new Property<long>(0, "(non-retail function) when the Whiteout that blows in the Esper Mountains began, or when the next one will, in unix time. Kept by the server")),
        ("esper_whiteout_minutes", new Property<long>(30, "(non-retail function) how long a Whiteout blows, in minutes")),
        ("soft_level_cap", new Property<long>(50, "Set the 'soft' level cap (current highest possible level of monsters)")),
        ("playtest_starting_level", new Property<long>(0, "Set the starting level for newly created characters. If above 1, also spawns new characters in Hotel Swank.")),
        ("watcher_wcid", new Property<long>(0, "(non-retail function) The WCID of the watcher that can appear when a player wakes a monster. Its weenie needs PropertyBool.IsWatcher. 0 turns these spawns off; watchers from generators aren't affected")),
        ("monster_visual_awareness_range", new Property<long>(30, "Set outdoors monster visual range.")),
        ("landblock_minimum_spawn_density", new Property<long>(8, "Set minimum spawn density for outdoor landblocks. Requires the 'increase_minimum_encounter_spawn_density' to be enabled.")),
        ("olthoi_north_camp_south_supply_level", new Property<long>(0, "Set the supply level of the Olthoi North Southern Camp.")),
        ("olthoi_north_camp_west_supply_level", new Property<long>(0, "Set the supply level of the Olthoi North Western Camp.")),
        ("olthoi_north_camp_north_supply_level", new Property<long>(0, "Set the supply level of the Olthoi North Northern Camp.")),
        ("olthoi_north_camp_south_supply_average_time", new Property<long>(0, "(non-retail function) when the Olthoi North Southern Camp's supply average was last worked out, in unix time. Kept by the server")),
        ("olthoi_north_camp_west_supply_average_time", new Property<long>(0, "(non-retail function) when the Olthoi North Western Camp's supply average was last worked out, in unix time. Kept by the server")),
        ("olthoi_north_camp_north_supply_average_time", new Property<long>(0, "(non-retail function) when the Olthoi North Northern Camp's supply average was last worked out, in unix time. Kept by the server")),
        ("olthoi_supply_max_donation", new Property<long>(250, "(non-retail function) the most supply points one donation to an Olthoi North camp can add. 10 points are 1%. See olthoi_supply_adaptive")),
        ("fragment_stability_phase_one", new Property<long>(0, "Phase One resonance stability tracker (0–15000 max)")),
        ("market_listing_max_price", new Property<long>(1_000_000_000, "Max market list price")),
        ("market_max_active_listings_per_account", new Property<long>(30, "Max listings per account")),
        ("scroll_writing_max_components", new Property<long>(10, "Maximum number of spell components that can be scribed onto a single Blank Scroll."))
    );

    public static readonly ReadOnlyDictionary<string, Property<double>> DefaultDoubleProperties = DictOf(
        ("cantrip_drop_rate", new Property<double>(1.0, "Scales the chance for cantrips to drop in each tier. Defaults to 1.0, as per end of retail")),
        ("minor_cantrip_drop_rate", new Property<double>(1.0, "Scales the chance for minor cantrips to drop, relative to other cantrip levels in the tier. Defaults to 1.0, as per end of retail")),
        ("major_cantrip_drop_rate", new Property<double>(1.0, "Scales the chance for major cantrips to drop, relative to other cantrip levels in the tier. Defaults to 1.0, as per end of retail")),
        ("epic_cantrip_drop_rate", new Property<double>(1.0, "Scales the chance for epic cantrips to drop, relative to other cantrip levels in the tier. Defaults to 1.0, as per end of retail")),
        ("legendary_cantrip_drop_rate", new Property<double>(1.0, "Scales the chance for legendary cantrips to drop, relative to other cantrip levels in the tier. Defaults to 1.0, as per end of retail")),
        ("advocate_fane_auto_bestow_level", new Property<double>(1, "the level that advocates are automatically bestowed by Advocate Fane if advocate_fane_auto_bestow is true")),
        ("aetheria_drop_rate", new Property<double>(1.0, "Modifier for Aetheria drop rate, 1 being normal")),
        ("anti_blink_door_width", new Property<double>(3.0, "(non-retail function) Width in units of the blocking plane anti-blink builds across a closed door, centered on the door's origin and perpendicular to its facing. Raise for wide gates, lower if legitimate movement beside a door is being rejected")),
        ("anti_blink_z_height_limit", new Property<double>(2.0, "(non-retail function) Anti-blink ignores closed doors whose Z differs from the lower end of the player's movement by more than this, so a door on the storey above or below is not tested against the path. A door origin sits at floor level and a jump clears about 1, so 2.0 still catches a blink through the door itself. (DreamWeave lowered this from 3.5 after a player on an upper floor 2.8 above a closed ground-floor door was falsely rubber-banded)")),
        ("chess_ai_start_time", new Property<double>(-1.0, "the number of seconds for the chess ai to start. defaults to -1 (disabled)")),
        ("encounter_delay", new Property<double>(1800, "the number of seconds a generator profile for regions is delayed from returning to free slots")),
        ("encounter_regen_interval", new Property<double>(600, "the number of seconds a generator for regions at which spawns its next set of objects")),
        ("equipmentsetid_drop_rate", new Property<double>(1.0, "Modifier for EquipmentSetID drop rate, 1 being normal")),
        ("destabilize_variance", new Property<double>(20.0, "Percent variance used by destabilize rolls. 20 means each eligible destabilize property rolls within a +/-20% range.")),
        ("fast_missile_modifier", new Property<double>(1.2, "The speed multiplier applied to fast missiles. Defaults to retail value of 1.2")),
        ("ignore_magic_armor_pvp_scalar", new Property<double>(1.0, "Scales the effectiveness of IgnoreMagicArmor (ie. hollow weapons) in pvp battles. 1.0 = full effectiveness / ignore all enchantments on armor (default), 0.5 = half effectiveness / use half enchantments from armor, 0.0 = no effectiveness / use full enchantments from armor")),
        ("ignore_magic_resist_pvp_scalar", new Property<double>(1.0, "Scales the effectiveness of IgnoreMagicResist (ie. hollow weapons) in pvp battles. 1.0 = full effectiveness / ignore all resistances from life enchantments (default), 0.5 = half effectiveness / use half resistances from life enchantments, 0.0 = no effectiveness / use full resistances from life enchantments")),
        ("luminance_modifier", new Property<double>(1.0, "Scales the amount of luminance received by players")),
        ("quest_lum_modifier", new Property<double>(0, "(non-retail function) scales the luminance quests give, on top of luminance_modifier. 0 gives none: this was its value before it was listed, unless the database set it")),
        ("cloak_cooldown_seconds", new Property<double>(5, "the least time between cloak procs, in seconds, with use_cloak_proc_custom_scale on")),
        ("cloak_max_proc_base", new Property<double>(0.25, "the base highest chance a cloak procs, 0 to 1, with use_cloak_proc_custom_scale on (for -200 cloaks too)")),
        ("cloak_max_proc_damage_percentage", new Property<double>(30, "with use_cloak_proc_custom_scale on, the percent of a player's health a hit must take for a cloak's highest proc chance")),
        ("cloak_min_proc_base", new Property<double>(0, "the lowest chance a cloak procs, 0 to 1, with use_cloak_proc_custom_scale on")),
        ("melee_max_angle", new Property<double>(0.0, "for melee players, the maximum angle before a TurnTo is required. retail appeared to have required a TurnTo even for the smallest of angle offsets.")),
        ("mob_awareness_range", new Property<double>(1.0, "Scales the distance the monsters become alerted and aggro the players")),
        ("pk_new_character_grace_period", new Property<double>(300, "the number of seconds, in addition to pk_respite_timer, that a player killer is set to non-player killer status after first exiting training academy")),
        ("pk_respite_timer", new Property<double>(300, "the number of seconds that a player killer is set to non-player killer status after dying to another player killer")),
        ("ps_cap", new Property<double>(8, "number of players required to trigger a portal storm")),
        ("ps_cooldown", new Property<double>(120, "(non-retail function) seconds after a portal storm before another can start in the same landblock")),
        ("ps_delay", new Property<double>(2, "(non-retail function) seconds between a portal storm reaching ps_cap and its players being teleported away")),
        ("ps_interval", new Property<double>(60, "(non-retail function) seconds between checks of each resonance zone for a portal storm")),
        ("rz_teleport_clearance", new Property<double>(0.5, "(non-retail function) meters of clearance above the ground a player is teleported to by a portal storm")),
        ("sz_shroudmsg", new Property<double>(60, "(non-retail function) seconds between the messages a shrouded player gets inside a shroud zone")),
        ("quest_mindelta_rate", new Property<double>(1.0, "scales all quest min delta time between solves, 1 being normal")),
        ("rare_drop_rate_percent", new Property<double>(0.04, "Adjust the chance of a rare to spawn as a percentage. Default is 0.04, or 1 in 2,500. Max is 100, or every eligible drop.")),
        ("rz_maxfall", new Property<double>(2, "maximum allowed vertical drop (in meters) when teleporting players via shroud or portal storm")),
        ("spellcast_max_angle", new Property<double>(20.0, "for advanced player spell casting, the maximum angle to target release a spell projectile. retail seemed to default to value of around 20, although some players seem to prefer a higher 45 degree angle")),
        ("trophy_drop_rate", new Property<double>(1.0, "Modifier for trophies dropped on creature death")),
        ("unlocker_window", new Property<double>(10.0, "The number of seconds a player unlocking a chest has exclusive access to first opening the chest.")),
        ("market_listing_lifetime_seconds", new Property<double>(60 * 60 * 24 * 7, "How long (in seconds) a player market listing remains active before it expires.")),
        ("market_listing_payout_fee", new Property<double>(0.05, "The fee for market listing sales.")),
        ("market_listing_cancellation_fee", new Property<double>(0.01, "The fee for market listing cancellations")),
        ("vendor_unique_rot_time", new Property<double>(300, "the number of seconds before unique items sold to vendors disappear")),
        ("vitae_penalty", new Property<double>(0.05, "the amount of vitae penalty a player gets per death")),
        ("vitae_penalty_max", new Property<double>(0.40, "the maximum vitae penalty a player can have")),
        ("void_pvp_modifier", new Property<double>(0.5, "Scales the amount of damage players take from Void Magic. Defaults to 0.5, as per retail. For earlier content where DRR isn't as readily available, this can be adjusted for balance.")),
        ("olthoi_assault_guard_credit", new Property<double>(10, "(non-retail function) how many front kills a Matron Guard counts for in the credit of the Olthoi North Assault")),
        ("olthoi_assault_min_credit", new Property<double>(3, "(non-retail function) the credit, in whole kills, that earns the reward of the Olthoi North Assault")),
        ("olthoi_debuff_discovery_per_stack", new Property<double>(0.03, "(non-retail function) how much each stack of an Olthoi North debuff adds to an olthoi's own drops and XP: 0.03 is 3%, as the acids say. Change it together with the debuff spells")),
        ("esper_frostbite_discovery", new Property<double>(0.01, "(non-retail function) how much each stack of Frostbite adds to drops and XP in the Esper Mountains: 0.01 is 1%. The spell sets the cold damage")),
        ("esper_firestorm_cooldown_hours", new Property<double>(3, "(non-retail function) hours from the start of one Firestorm of Mount Esper in which no points count toward the next")),
        ("esper_firestorm_points", new Property<double>(0, "(non-retail function) points toward the next Firestorm of Mount Esper: 1 for each kill in the cold, and more for held fires and won encounters. They fade by 15 an hour. Kept by the server")),
        ("esper_firestorm_roll", new Property<double>(0, "(non-retail function) what esper_firestorm_threshold is multiplied by for the next Firestorm, rolled from 1 to 2. 0 to roll again. Kept by the server")),
        ("esper_firestorm_threshold", new Property<double>(300, "(non-retail function) the points Mount Esper needs before a Firestorm can rise. Rolled between this and double it for each one. Past it the chance is 10% a minute, up to 50% at double")),
        ("esper_whiteout_max_hours", new Property<double>(3, "(non-retail function) the most hours from the start of one Whiteout storm in the Esper Mountains to the next. 0 for none. Needs the EsperWhiteout event")),
        ("esper_whiteout_min_hours", new Property<double>(2, "(non-retail function) the least hours from the start of one Whiteout storm in the Esper Mountains to the next. See esper_whiteout_max_hours")),
        ("frigid_damage_divisor", new Property<double>(2, "(non-retail function) what the damage of the frigid air is divided by: each heartbeat deals (elevation - 200) / this, before protection. 1 for full damage, higher for less. 0 or less counts as 1. See frigid_damage")),
        ("esper_frostbite_tick_seconds", new Property<double>(60, "(non-retail function) seconds in the cold between ticks of Frostbite. Each adds one stack above height 200, two above 300, three above 400 and so on. See esper_frostbite_spell")),
        ("olthoi_north_camp_south_supply_average", new Property<double>(0, "(non-retail function) the Olthoi North Southern Camp's recent donations per hour, in supply points. Kept by the server")),
        ("olthoi_north_camp_west_supply_average", new Property<double>(0, "(non-retail function) the Olthoi North Western Camp's recent donations per hour, in supply points. Kept by the server")),
        ("olthoi_north_camp_north_supply_average", new Property<double>(0, "(non-retail function) the Olthoi North Northern Camp's recent donations per hour, in supply points. Kept by the server")),
        ("olthoi_supply_target_per_hour", new Property<double>(18, "(non-retail function) donations per hour, in supply points, at which a donation to an Olthoi North camp is worth its normal amount. 10 points are 1%. See olthoi_supply_adaptive")),
        ("olthoi_supply_exponent", new Property<double>(0.9, "(non-retail function) how strongly a donation's worth follows the traffic: (target / average) ^ this. 0 for not at all, 1 for the same supply at any traffic. See olthoi_supply_adaptive")),
        ("olthoi_supply_min_worth", new Property<double>(0.05, "(non-retail function) the least a donation to an Olthoi North camp is worth, times its normal amount. See olthoi_supply_adaptive")),
        ("olthoi_supply_max_worth", new Property<double>(5, "(non-retail function) the most a donation to an Olthoi North camp is worth, times its normal amount. See olthoi_supply_adaptive")),
        ("olthoi_supply_average_hours", new Property<double>(72, "(non-retail function) how many hours an Olthoi North camp's donation average looks back over")),
        ("xp_modifier", new Property<double>(1.0, "scales the amount of xp received by players")),
        ("rested_xp_bonus", new Property<double>(1.0, "(non-retail function) how much more experience kills earn while a player has rested experience, which the extra is taken from: 1.0 doubles it. See rested_xp")),
        ("rested_xp_offline_rate", new Property<double>(0.5, "(non-retail function) how fast rested experience builds up while a player is logged out, as a share of the rate resting in a town: 0.5 is half, 1 the same, 0 none. See rested_xp")),
        ("rested_xp_slowdown_per_level", new Property<double>(0.5, "(non-retail function) how much slower rested experience builds up for each full level's cost a player has already rested: 0.5 halves it: the first level's worth comes at full speed, the second at half, the third at a quarter. 0 for no slowdown, 1 to stop at a level. See rested_xp")),
        ("rested_xp_kills_per_hour", new Property<double>(5, "(non-retail function) how much rested experience an hour of rest in a town builds up, in kills of a same-level monster's worth: 5 is five kills' worth, so it keeps pace with kill XP at every level (5% of a level an hour at 10, 1% at 50). Logged out, rested_xp_offline_rate of that. See rested_xp")),
        ("rested_xp_max_levels", new Property<double>(0, "(non-retail function) the most rested experience a player can have, as levels of what their current level costs: 1.5 is a level and a half. 0 for no most, rested_xp_slowdown_per_level alone slowing it as it grows. See rested_xp")),
        ("mana_cost_multiplier", new Property<double>(1.0, "scales mana costs for spells")),
        ("player_spell_damage_multiplier", new Property<double>(1.0, "scales damage for player spells")),
        ("monster_spell_damage_multiplier", new Property<double>(1.0, "scales damage for monster spells")),
        ("heal_spell_multiplier", new Property<double>(1.0, "scales the health restored by heal spells")),
        ("town_events_base_threshold", new Property<double>(150, "(non-retail function) The unrest a town needs before it can be attacked (TownEventManager). Each town's threshold is rolled between this and double it, after every attack, then lowered 5% for each guard supply level. A change counts at once, keeping each town's roll")),
        ("watcher_spawn_chance", new Property<double>(0, "(non-retail function) The chance, 0 to 1, that a watcher (watcher_wcid) appears when a player wakes a monster that has loot")),
        ("watcher_spawn_delay", new Property<double>(0, "(non-retail function) The longest a watcher waits before it appears, in seconds")),
        ("watcher_spawn_radius", new Property<double>(0, "(non-retail function) The furthest a watcher appears from the monster that was woken, in meters")),
        ("creature_part_bonus_chance", new Property<double>(0.5, "(non-retail function) The chance, 0 to 1, that a creature with a creature part family but normal loot (Olthoi, mites, penguins, tuskers and so on) also drops one part of its tier on death. Creatures on a parts-only treasure (animals, golems, crystals, spirits) don't get this extra roll")),
        ("armor_treatment_bonus", new Property<double>(0.10, "(non-retail function) How much an armor treatment (Tempering Compound, Hide Dubbin, Fur Lining) raises a piece's protection against its damage types, as a share of the piece's own ArmorModVs value: 0.10 turns 1.0 into 1.1. Read on every hit, so a change counts at once")),
        ("found_recipe_humanoid_chance", new Property<double>(1.0 / 300, "(non-retail function) The chance a humanoid (drudges, tumeroks, lugians, humans and the like) drops a found recipe of its tier when it dies: 1/300 by default")),
        ("found_recipe_chest_chance", new Property<double>(1.0 / 30, "(non-retail function) The chance a treasure chest holds a found recipe of its tier each time it fills: 1/30 by default")));

    public static readonly ReadOnlyDictionary<string, Property<string>> DefaultStringProperties = DictOf(
        ("content_folder", new Property<string>("Content", "for content creators to live edit weenies. defaults to Content folder found in same directory as ACE.Server.dll")),
        ("turbine_chat_webhook", new Property<string>("", "a Discord webhook URL that global chat channels are posted to. Empty posts nothing")),
        ("capstone_instanced_dungeons", new Property<string>("*", "Capstone dungeons that open as a private instance for each fellowship, not as one of their numbered copies. * is every one (the default), or a comma separated list of dungeon names as they are in the AssignCapstoneDungeon emote. Empty means every dungeon uses its copies.")),
        ("dat_older_warning_msg", new Property<string>("Your DAT files are incomplete.\nThis server does not support dynamic DAT updating at this time.\nPlease visit https://emulator.ac/how-to-play to download the complete DAT files.", "Warning message displayed (if show_dat_warning is true) to player if client attempts DAT download from server")),
        ("dat_newer_warning_msg", new Property<string>("Your DAT files are newer than expected.\nPlease visit https://emulator.ac/how-to-play to download the correct DAT files.", "Warning message displayed (if show_dat_warning is true) to player if client connects to this server")),
        ("death_persistent_spells", new Property<string>("", "(non-retail function) ids of spells that stay on a player through death, separated by commas")),
        ("olthoi_damage_spells", new Property<string>("", "(non-retail function) spells that add damage to olthoi while a player has them, with how much: \"6900:0.05, 6901:0.075\". The best one counts")),
        ("popup_header", new Property<string>("Welcome to Asheron's Call!", "Welcome message displayed when you log in")),
        ("popup_welcome", new Property<string>("To begin your training, speak to the Society Greeter. Walk up to the Society Greeter using the 'W' key, then double-click on her to initiate a conversation.", "Welcome message popup in training halls")),
        ("popup_welcome_olthoi", new Property<string>("Welcome to the Olthoi hive! Be sure to talk to the Olthoi Queen to receive the Olthoi protections granted by the energies of the hive.", "Welcome message displayed on the first login for an Olthoi Player")),
        ("popup_motd", new Property<string>("", "Popup message of the day")),
        ("proxycheck_api_key", new Property<string>("", "optional proxycheck.io API key used when block_vpn_connections is enabled. Without a key, proxycheck.io allows a limited number of lookups per day")),
        ("server_motd", new Property<string>("", "Server message of the day")),
        ("shrouded_regions", new Property<string>("", "(non-retail function) the outdoor regions that Shroud players above shrouded_region_free_level, separated by commas: esper, olthoi. Empty for none")),
        ("town_events_unrest", new Property<string>("", "(non-retail function) Every town's unrest for town events, its threshold roll and its cooldown, as JSON, kept by the server (TownEventManager) so a restart doesn't reset them. Set a town's with @townevent unrest rather than editing this")),
        ("town_events_supply", new Property<string>("","(non-retail function) Every town's guard supply for town events, as JSON, kept by the server (TownSupply). Set a town's with @townevent supply rather than editing this")),
        ("log_spell_damage_players", new Property<string>("", "(non-retail function) with log_spell_damage on, only log spell hits cast by or landing on these characters: a comma separated list of character names. Empty logs every spell hit that involves a player")),
        ("vpn_account_whitelist", new Property<string>("", "comma separated list of account names that are allowed to connect from a VPN / proxy when block_vpn_connections is enabled"))
    );
}
