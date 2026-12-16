using ACE.Entity.Enum;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class SidePackSpaceTests
{
    [TestMethod]
    public void OrdinaryPack_HoldsAnyItem()
    {
        // an ordinary pack has no MerchandiseItemTypes property at all; NPC gifts counted no side pack when this was false
        Assert.IsTrue(Container.HoldsAnyItemType(null));
        Assert.IsTrue(Container.HoldsAnyItemType(0));
    }

    [TestMethod]
    public void SpecializedPack_DoesNotHoldAnyItem()
    {
        Assert.IsFalse(Container.HoldsAnyItemType((int)ItemType.TinkeringMaterial));
        Assert.IsFalse(Container.HoldsAnyItemType((int)ItemType.CraftFletchingIntermediate));
    }
}
