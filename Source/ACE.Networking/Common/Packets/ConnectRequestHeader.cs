using System;
using System.Buffers.Binary;

namespace ACE.Networking.Common.Packets
{
    /// <summary>
    /// What a connect request carries: the server's answer to a login request that it takes.<para />
    /// retail: CConnectHeader
    /// </summary>
    public struct ConnectRequestHeader
    {
        public double ServerTime;

        /// <summary>
        /// The client sends it back in its connect response
        /// </summary>
        public ulong Cookie;

        /// <summary>
        /// The id that the client puts in the header of its packets from here on
        /// </summary>
        public uint NetId;

        /// <summary>
        /// The seed of the checksum keys of the server's packets
        /// </summary>
        public uint ServerSeed;

        /// <summary>
        /// The seed of the checksum keys of the client's packets
        /// </summary>
        public uint ClientSeed;

        public uint Unknown;

        /// <param name="bytes"><see cref="WireFormat.ConnectRequestSize"/> bytes, as <see cref="InboundPacket.ConnectRequest"/> has them</param>
        public static ConnectRequestHeader Read(ReadOnlySpan<byte> bytes)
        {
            return new ConnectRequestHeader
            {
                ServerTime = BinaryPrimitives.ReadDoubleLittleEndian(bytes),
                Cookie = BinaryPrimitives.ReadUInt64LittleEndian(bytes.Slice(8)),
                NetId = BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(16)),
                ServerSeed = BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(20)),
                ClientSeed = BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(24)),
                Unknown = BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(28))
            };
        }

        /// <param name="destination"><see cref="WireFormat.ConnectRequestSize"/> bytes, for <see cref="PacketWriter.WriteConnectRequest"/></param>
        public readonly void Write(Span<byte> destination)
        {
            BinaryPrimitives.WriteDoubleLittleEndian(destination, ServerTime);
            BinaryPrimitives.WriteUInt64LittleEndian(destination.Slice(8), Cookie);
            BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(16), NetId);
            BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(20), ServerSeed);
            BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(24), ClientSeed);
            BinaryPrimitives.WriteUInt32LittleEndian(destination.Slice(28), Unknown);
        }
    }
}
