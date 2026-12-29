using System.Collections.Generic;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.Entity;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class ThrownWeaponTests
{
    private const int StartingDamage = 68;

    [TestMethod]
    public void AQuestWeaponsRollFliesWithIt()
    {
        var dagger = CreateDagger();
        dagger.Damage = 81;
        dagger.DamageVariance = 0.4;
        dagger.WeaponOffense = 1.18;

        var projectile = CreateDagger();
        Creature.CopyStatsToProjectile(dagger, projectile);

        Assert.AreEqual(81, projectile.Damage);
        Assert.AreEqual(0.4, projectile.DamageVariance);
        Assert.AreEqual(1.18, projectile.WeaponOffense);
        Assert.AreEqual(81, projectile.GetBaseDamage().MaxDamage, "what a hit reads");
    }

    [TestMethod]
    public void ARimeCoresDamageTypeFliesWithIt()
    {
        var dagger = CreateDagger();
        Infusion.Apply(dagger, InfusionKind.RimeCore);

        var projectile = CreateDagger();
        Creature.CopyStatsToProjectile(dagger, projectile);

        Assert.AreEqual(DamageType.Cold, projectile.W_DamageType);
        Assert.AreEqual(UiEffects.Frost, projectile.UiEffects);
    }

    [TestMethod]
    public void AnUnchangedThrownWeaponFliesAsItWas()
    {
        var projectile = CreateDagger();
        Creature.CopyStatsToProjectile(CreateDagger(), projectile);

        Assert.AreEqual(StartingDamage, projectile.Damage);
        Assert.AreEqual(0.6, projectile.DamageVariance);
        Assert.AreEqual(DamageType.Pierce, projectile.W_DamageType);
        Assert.IsNull(projectile.UiEffects);
    }

    [TestMethod]
    public void AmmunitionOnlyHandsOverMatchStats()
    {
        var arrow = new Ammunition(CreateWeenie(WeenieType.Ammunition), new ObjectGuid(0x80000003));
        var projectile = new Ammunition(CreateWeenie(WeenieType.Ammunition), new ObjectGuid(0x80000004));

        arrow.Damage = 90;
        Creature.CopyStatsToProjectile(arrow, projectile);
        Assert.AreEqual(StartingDamage, projectile.Damage);

        var stats = new MatchStats();
        stats.Ints[PropertyInt.Damage] = 20;
        arrow.SetMatchStats(stats);
        Creature.CopyStatsToProjectile(arrow, projectile);
        Assert.AreEqual(20, projectile.Damage);
    }

    private static Missile CreateDagger() => new(CreateWeenie(WeenieType.Missile), new ObjectGuid(0x80000002));

    private static Weenie CreateWeenie(WeenieType type) =>
        new()
        {
            WeenieClassId = 999999,
            ClassName = "throwntest",
            WeenieType = type,
            PropertiesInt = new Dictionary<PropertyInt, int>
            {
                [PropertyInt.ItemType] = (int)ItemType.MissileWeapon,
                [PropertyInt.Damage] = StartingDamage,
                [PropertyInt.DamageType] = (int)DamageType.Pierce,
            },
            PropertiesFloat = new Dictionary<PropertyFloat, double> { [PropertyFloat.DamageVariance] = 0.6, [PropertyFloat.WeaponOffense] = 1.12 },
            PropertiesBool = new Dictionary<PropertyBool, bool> { [PropertyBool.UnlimitedUse] = true },
        };
}
