using System;
using ACE.Entity.Enum;
using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

/// <summary>
/// Which WCIDs are foolproof salvage, and that they never overlap the ordinary salvage stacks
/// </summary>
[TestClass]
public class FoolproofSalvageTests
{
    [DataTestMethod]
    [DataRow(MaterialType.Iron)]
    [DataRow(MaterialType.Linen)]
    [DataRow(MaterialType.MattekarHide)]
    [DataRow(MaterialType.Teak)]
    public void AMaterialsWcidIsFoolproof(MaterialType material)
    {
        Assert.IsTrue(SalvageStacks.IsFoolproofWcid(SalvageStacks.FoolproofBaseWcid + (uint)material));
    }

    [DataTestMethod]
    [DataRow(1059800u)] // no material
    [DataRow(1059803u)] // Cloth, a heading with no salvage
    [DataRow(1059878u)] // past Teak
    [DataRow(1059890u)] // the vendor's test jewels
    [DataRow(20986u)] // a legacy bag of Iron
    public void OtherWcidsAreNot(uint wcid)
    {
        Assert.IsFalse(SalvageStacks.IsFoolproofWcid(wcid));
    }

    [TestMethod]
    public void NoWcidIsBothAStackAndFoolproof()
    {
        foreach (var material in Enum.GetValues<MaterialType>())
        {
            Assert.IsFalse(SalvageStacks.IsStackWcid(SalvageStacks.FoolproofBaseWcid + (uint)material));

            for (var tier = SalvageStacks.MinTier; tier <= SalvageStacks.MaxTier; tier++)
            {
                Assert.IsFalse(SalvageStacks.IsFoolproofWcid(SalvageStacks.GetWcid(material, tier)));
            }
        }
    }
}
