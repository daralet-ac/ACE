using System.Collections.Generic;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Entity.Models;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

/// <summary>
/// Closing a bank golem resets it for the next player. It used to be replaced by a new object, which left the old one's
/// physics object in the landblock, and in time players who came by were sent no golem at all.
/// </summary>
[TestClass]
public class BankCloseTests
{
    [TestMethod]
    public void Close_LeavesTheBankReadyForTheNextPlayer()
    {
        var bank = OpenBank();

        bank.Close(null);

        Assert.IsFalse(bank.IsOpen);
        Assert.AreEqual(0u, bank.Viewer);
        Assert.AreEqual(0f, bank.Translucency);
        Assert.IsFalse(bank.BankInventoryLoaded);
        Assert.IsFalse(bank.IsDestroyed);
        CollectionAssert.Contains(Storage.BankChests, bank, "it's still a bank to check for copies of an item");

        bank.OnDestroy();
    }

    [TestMethod]
    public void Close_LetsGoOfTheItemsWithoutDestroyingThem()
    {
        // destroying an item deletes it from the database, and these are what the player has banked
        var bank = OpenBank();
        var item = new GenericObject(MakeWeenie(999998, WeenieType.Generic), new ObjectGuid(0x80000002));
        bank.Inventory[item.Guid] = item;

        bank.Close(null);

        Assert.AreEqual(0, bank.Inventory.Count);
        Assert.IsFalse(item.IsDestroyed);

        bank.OnDestroy();
    }

    [TestMethod]
    public void CapacityFor_FitsWhatWasBankedBeforeTheLimit()
    {
        Assert.AreEqual((byte)30, Storage.CapacityFor(30, 0));
        Assert.AreEqual((byte)30, Storage.CapacityFor(30, 30));
        Assert.AreEqual((byte)41, Storage.CapacityFor(30, 41));

        // one byte on the wire, and -1 is no limit
        Assert.AreEqual((byte)255, Storage.CapacityFor(30, 400));
        Assert.AreEqual((byte)255, Storage.CapacityFor(-1, 5));
    }

    private static Storage OpenBank()
    {
        return new Storage(MakeWeenie(999999, WeenieType.Storage), new ObjectGuid(0x7BD9F00F))
        {
            IsOpen = true,
            Viewer = 0x50000001,
            Translucency = 1f,
        };
    }

    private static Weenie MakeWeenie(uint weenieClassId, WeenieType type)
    {
        return new Weenie
        {
            WeenieClassId = weenieClassId,
            ClassName = "bankclosetest",
            WeenieType = type,
            PropertiesString = new Dictionary<PropertyString, string> { [PropertyString.Name] = "Bank Test" },
        };
    }
}
