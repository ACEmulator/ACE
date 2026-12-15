using System;
using System.Buffers.Binary;

using ACE.Networking.Common;

namespace ACE.Networking.Client
{
    /// <summary>
    /// A whole message from the server, put together from its fragments
    /// </summary>
    public readonly struct InboundMessage
    {
        public InboundMessage(GameMessageGroup queue, ReadOnlyMemory<byte> data)
        {
            Queue = queue;
            Data = data;
        }

        /// <summary>
        /// The queue that the server sent it in
        /// </summary>
        public GameMessageGroup Queue { get; }

        /// <summary>
        /// The message, which starts with its opcode
        /// </summary>
        public ReadOnlyMemory<byte> Data { get; }

        /// <summary>
        /// The first 4 bytes, or 0 for a message shorter than that
        /// </summary>
        public uint Opcode => Data.Length >= 4 ? BinaryPrimitives.ReadUInt32LittleEndian(Data.Span) : 0;
    }
}
