using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Managers;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class WatcherTests
{
    private static uint nextGuid = 0x80000100;

    /// <summary>
    /// A creature made without its constructor, which needs the client dat files
    /// </summary>
    private static Creature Make(bool watcher)
    {
        var weenie = new Weenie
        {
            WeenieClassId = 999997,
            WeenieType = WeenieType.Generic,
            PropertiesBool = new Dictionary<PropertyBool, bool>
            {
                { PropertyBool.Attackable, true },
                { PropertyBool.UseArchetypeSystem, true },
                { PropertyBool.IsWatcher, watcher }
            }
        };

        var source = new GenericObject(weenie, new ObjectGuid(nextGuid++));
        var creature = (Creature)RuntimeHelpers.GetUninitializedObject(typeof(Creature));

        const BindingFlags fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        foreach (var field in typeof(WorldObject).GetFields(fields))
        {
            field.SetValue(creature, field.GetValue(source));
        }

        return creature;
    }

    [TestMethod]
    public void Watcher_NeverWakes_AndKeepsNoTarget()
    {
        var watcher = Make(true);
        watcher.AttackTarget = Make(false);

        watcher.WakeUp();

        Assert.IsFalse(watcher.IsAwake);
        Assert.AreEqual(Creature.State.Idle, watcher.MonsterState);
        Assert.IsNull(watcher.AttackTarget);
    }

    [TestMethod]
    public void OtherCreatures_StillWake()
    {
        var monster = Make(false);
        var target = Make(false);
        monster.AttackTarget = target;

        monster.WakeUp(false);

        Assert.IsTrue(monster.IsAwake);
        Assert.AreSame(target, monster.AttackTarget);
    }

    /// <summary>
    /// Generators refuse attackable creatures without UseArchetypeSystem, so a watcher keeps it on and is skipped by the scaling
    /// </summary>
    [TestMethod]
    public void Watcher_IsNotScaled_ButCanBeGenerated()
    {
        var watcher = Make(true);

        Assert.IsTrue(watcher.UseArchetypeSystem);
        Assert.IsFalse(watcher.ArchetypeSystemApplies);
        Assert.IsTrue(Make(false).ArchetypeSystemApplies);
    }

    [TestMethod]
    public void RandomWatchers_AreOffByDefault()
    {
        Assert.AreEqual(0, DefaultPropertyManager.DefaultLongProperties["watcher_wcid"].Item);
    }

    [TestMethod]
    public void OnlyRealMonsters_AreShown()
    {
        static Weenie Monster(string name, bool watcher = false, WeenieType type = WeenieType.Creature) => new()
        {
            WeenieType = type,
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = name },
            PropertiesBool = new Dictionary<PropertyBool, bool>
            {
                [PropertyBool.UseArchetypeSystem] = true,
                [PropertyBool.IsWatcher] = watcher
            }
        };

        Assert.IsTrue(Creature.CanShowWatcherAs(Monster("Drudge")));
        Assert.IsFalse(Creature.CanShowWatcherAs(Monster("")));
        Assert.IsFalse(Creature.CanShowWatcherAs(Monster("Drudge", watcher: true)));
        Assert.IsFalse(Creature.CanShowWatcherAs(Monster("Camp", type: WeenieType.Generic)));
    }
}
