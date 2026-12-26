using System.Collections.Generic;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class FindPackWithRoomTests
{
    private static uint _nextGuid = 0x80000001;

    [TestMethod]
    public void MainPackComesFirstWhileItHasRoom()
    {
        var main = CreatePack(1);
        Add(main, CreatePack(1));

        Assert.AreSame(main, main.FindPackWithRoom(CreateTrophy()));
    }

    [TestMethod]
    public void FullMainPack_UsesTheFirstSidePackThatCanTakeIt()
    {
        var main = CreatePack(1);
        Add(main, CreateTrophy());

        var full = CreatePack(1);
        Add(full, CreateTrophy());
        Add(main, full, 0);

        // a Quiver, say
        Add(main, CreatePack(24, ItemType.MissileWeapon), 1);

        var trophyPack = CreatePack(60, ItemType.Misc);
        Add(main, trophyPack, 2);
        Add(main, CreatePack(24), 3);

        Assert.AreSame(trophyPack, main.FindPackWithRoom(CreateTrophy()));
    }

    [TestMethod]
    public void NullWhenEveryPackIsFull()
    {
        var main = CreatePack(1);
        Add(main, CreateTrophy());

        var full = CreatePack(1);
        Add(full, CreateTrophy());
        Add(main, full);

        Assert.IsNull(main.FindPackWithRoom(CreateTrophy()));
    }

    private static void Add(Container container, WorldObject item, int placement = 0)
    {
        item.PlacementPosition = placement;
        container.Inventory.Add(item.Guid, item);
    }

    private static Container CreatePack(int capacity, ItemType holds = ItemType.None)
    {
        var weenie = CreateWeenie(WeenieType.Container, ItemType.Container);
        weenie.PropertiesInt[PropertyInt.ItemsCapacity] = capacity;
        weenie.PropertiesInt[PropertyInt.MerchandiseItemTypes] = (int)holds;
        weenie.PropertiesBool = new Dictionary<PropertyBool, bool> { [PropertyBool.RequiresBackpackSlot] = true };

        return new Container(weenie, new ObjectGuid(_nextGuid++));
    }

    private static WorldObject CreateTrophy()
    {
        return new GenericObject(CreateWeenie(WeenieType.Generic, ItemType.Misc), new ObjectGuid(_nextGuid++));
    }

    private static Weenie CreateWeenie(WeenieType weenieType, ItemType itemType)
    {
        return new Weenie
        {
            WeenieClassId = 1,
            ClassName = "test",
            WeenieType = weenieType,
            PropertiesInt = new Dictionary<PropertyInt, int> { [PropertyInt.ItemType] = (int)itemType },
        };
    }
}
