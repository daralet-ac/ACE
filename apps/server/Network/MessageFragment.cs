using System;
using ACE.Server.Network.GameMessages;
using Serilog;

namespace ACE.Server.Network;

internal class MessageFragment
{
    private readonly ILogger _log = Log.ForContext<MessageFragment>();

    public GameMessage Message { get; private set; }

    public uint Sequence { get; set; }

    public ushort Index { get; set; }

    public ushort Count { get; set; }

    public int DataLength => (int)Message.Data.Length;

    public int DataRemaining { get; private set; }

    public int NextSize
    {
        get
        {
            var dataSize = DataRemaining;
            if (dataSize > PacketFragment.MaxFragmentDataSize)
            {
                dataSize = PacketFragment.MaxFragmentDataSize;
            }

            return PacketFragmentHeader.HeaderSize + dataSize;
        }
    }

    public int TailSize => PacketFragmentHeader.HeaderSize + (DataLength % PacketFragment.MaxFragmentDataSize);

    public bool TailSent { get; private set; }

    public MessageFragment(GameMessage message, uint sequence)
    {
        Message = message;
        DataRemaining = DataLength;
        Sequence = sequence;
        Count = (ushort)(Math.Ceiling((double)DataLength / PacketFragment.MaxFragmentDataSize));
        Index = 0;
        if (Count == 1)
        {
            TailSent = true;
        }

        _log.Verbose("Sequence {0}, count {1}, DataRemaining {2}", sequence, Count, DataRemaining);
    }

    public ServerPacketFragment GetTailFragment()
    {
        var index = (ushort)(Count - 1);
        TailSent = true;
        return CreateServerFragment(index);
    }

    public ServerPacketFragment GetNextFragment()
    {
        return CreateServerFragment(Index++);
    }

    private ServerPacketFragment CreateServerFragment(ushort index)
    {
        _log.Verbose("Creating ServerFragment for index {0}", index);
        if (index >= Count)
        {
            throw new ArgumentOutOfRangeException("index", index, "Passed index is greater then computed count");
        }

        var position = index * PacketFragment.MaxFragmentDataSize;
        if (position > DataLength)
        {
            throw new ArgumentOutOfRangeException("index", index, "Passed index computes to invalid position size");
        }

        if (DataRemaining <= 0)
        {
            throw new InvalidOperationException("There is no data remaining");
        }

        var dataToSend = DataLength - position;
        if (dataToSend > PacketFragment.MaxFragmentDataSize)
        {
            dataToSend = PacketFragment.MaxFragmentDataSize;
        }

        if (DataRemaining < dataToSend)
        {
            throw new InvalidOperationException("More data to send then data remaining!");
        }

        // Copy dataToSend bytes starting at position. A broadcast sends the same message to many sessions, whose packets are
        // built in parallel, so this must not move the shared stream's position (Seek / Read).
        var data = Message.Data.GetBuffer().AsSpan(position, dataToSend).ToArray();

        // Build ServerPacketFragment structure
        var fragment = new ServerPacketFragment(data);
        fragment.Header.Sequence = Sequence;
        fragment.Header.Id = 0x80000000;
        fragment.Header.Count = Count;
        fragment.Header.Index = index;
        fragment.Header.Queue = (ushort)Message.Group;

        DataRemaining -= dataToSend;
        _log.Verbose(
            "Done creating ServerFragment for index {0}. After reading {1} DataRemaining {2}",
            index,
            dataToSend,
            DataRemaining
        );
        return fragment;
    }
}
