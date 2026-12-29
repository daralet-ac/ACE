using System;
using System.Linq;
using System.Threading.Tasks;
using ACE.Server.Network;
using ACE.Server.Network.GameMessages;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.Server.Tests;

[TestClass]
public class MessageFragmentTests
{
    private class TestMessage : GameMessage
    {
        public TestMessage(byte[] data)
            : base(GameMessageOpcode.None, GameMessageGroup.UIQueue)
        {
            Writer.Write(data);
        }
    }

    [TestMethod]
    public void Fragments_SplitAMessageInOrder()
    {
        var data = TestData(1000);

        CollectionAssert.AreEqual(data, ReadAll(new TestMessage(data), 1));
    }

    [TestMethod]
    public void Fragments_OfAMessageSentToManySessionsAtOnceAreIntact()
    {
        // a broadcast queues one message for many sessions, and NetworkManager builds their packets in parallel
        var data = TestData(5000);
        var message = new TestMessage(data);

        Parallel.For(
            0,
            20000,
            new ParallelOptions { MaxDegreeOfParallelism = 8 },
            i => Assert.IsTrue(data.AsSpan().SequenceEqual(ReadAll(message, (uint)i)), $"session {i} got corrupt data")
        );
    }

    private static byte[] TestData(int length) => Enumerable.Range(0, length).Select(i => (byte)(i % 251)).ToArray();

    private static byte[] ReadAll(GameMessage message, uint sequence)
    {
        var fragment = new MessageFragment(message, sequence);

        return Enumerable.Range(0, fragment.Count).SelectMany(_ => fragment.GetNextFragment().Data).ToArray();
    }
}
