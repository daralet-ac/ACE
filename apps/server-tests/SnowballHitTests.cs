using ACE.Server.WorldObjects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class SnowballHitTests
{
    [TestMethod]
    public void TheLastHitKnocksDownAndTheCountStartsOver()
    {
        var hits = 0;

        for (var round = 0; round < 2; round++)
        {
            Assert.IsFalse(SnowballHit.Count(ref hits, 3));
            Assert.IsFalse(SnowballHit.Count(ref hits, 3));
            Assert.IsTrue(SnowballHit.Count(ref hits, 3));
            Assert.AreEqual(0, hits);
        }
    }

    [TestMethod]
    public void WhatHasNoNumberIsNeverKnockedDown()
    {
        var hits = 0;

        Assert.IsFalse(SnowballHit.Count(ref hits, 0));
        Assert.AreEqual(0, hits);
    }
}
