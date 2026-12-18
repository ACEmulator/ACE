using System;
using System.Buffers.Binary;

using ACE.Networking.Client;
using ACE.Networking.Client.Protocol;
using ACE.Networking.Common.Packets;

namespace ACE.Networking.Tests.Client
{
    /// <summary>
    /// A datagram that a client under test sent, with when and where to
    /// </summary>
    internal sealed class SentDatagram
    {
        public byte[] Data;
        public ServerPort Port;
        public double Time;

        public uint Sequence => BinaryPrimitives.ReadUInt32LittleEndian(Data);

        public PacketHeaderFlags Flags => (PacketHeaderFlags)BinaryPrimitives.ReadUInt32LittleEndian(Data.AsSpan(4));

        public ushort Id => BinaryPrimitives.ReadUInt16LittleEndian(Data.AsSpan(12));

        public ushort Interval => BinaryPrimitives.ReadUInt16LittleEndian(Data.AsSpan(14));

        public ushort Iteration => BinaryPrimitives.ReadUInt16LittleEndian(Data.AsSpan(18));

        public bool Has(PacketHeaderFlags flag)
        {
            return (Flags & flag) != 0;
        }
    }
}
