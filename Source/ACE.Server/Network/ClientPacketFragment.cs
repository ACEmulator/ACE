using System;
using System.IO;

using ACE.Common.Cryptography;

namespace ACE.Server.Network
{
    public class ClientPacketFragment : PacketFragment
    {
        public bool Unpack(BinaryReader payload)
        {
            Header.Unpack(payload);

            if (Header.Size - PacketFragmentHeader.HeaderSize < 0)
                return false;

            if (Header.Size > 464)
                return false;

            Data = payload.ReadBytes(Header.Size - PacketFragmentHeader.HeaderSize);

            return true;
        }

        /// <summary>
        /// Reads a fragment straight from the bytes of a packet, and copies only its data.
        /// </summary>
        /// <param name="offset">Where the fragment starts in buffer. Moved to the end of the fragment.</param>
        /// <param name="end">Where the packet's data ends in buffer</param>
        internal bool Unpack(byte[] buffer, ref int offset, int end)
        {
            if (end - offset < PacketFragmentHeader.HeaderSize)
                return false;

            Header.Unpack(buffer, offset);

            if (Header.Size - PacketFragmentHeader.HeaderSize < 0)
                return false;

            if (Header.Size > 464)
                return false;

            offset += PacketFragmentHeader.HeaderSize;

            // As BinaryReader.ReadBytes does, take what is there when the packet ends before the fragment does
            var size = Math.Min(Header.Size - PacketFragmentHeader.HeaderSize, end - offset);

            Data = new ReadOnlySpan<byte>(buffer, offset, size).ToArray();

            offset += size;

            return true;
        }

        public uint CalculateHash32()
        {
            Span<byte> buffer = stackalloc byte[PacketFragmentHeader.HeaderSize];

            Header.Pack(buffer);

            uint fragmentChecksum = Hash32.Calculate(buffer, buffer.Length) + Hash32.Calculate(Data, Data.Length);

            return fragmentChecksum;
        }
    }
}
