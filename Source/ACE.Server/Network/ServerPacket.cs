using System;
using System.IO;

using ACE.Common.Cryptography;

namespace ACE.Server.Network
{
    public class ServerPacket : Packet
    {
        // TODO: I don't know why this value is 464. The reasoning and math needs to be documented here.
        public const int MaxPacketSize = 464;

        /// <summary>
        /// Make sure you call InitializeDataWriter() before you use this
        /// </summary>
        public BinaryWriter DataWriter { get; private set; }

        private uint finalChecksum;
        private uint issacXor;
        private bool issacXorSet;
        public uint IssacXor
        {
            get => issacXor;
            set
            {
                if (issacXorSet)
                    throw new InvalidOperationException("IssacXor can only be set once!");

                issacXorSet = true;
                issacXor = value;
            }
        }

        /// <summary>
        /// This will initailize DataWriter for use.
        /// </summary>
        public void InitializeDataWriter(int initialCapacity = 32) // 32 is the max length I saw in Pack() todo: audit this again
        {
            if (DataWriter == null)
            {
                Data = new MemoryStream(initialCapacity);
                DataWriter = new BinaryWriter(Data);
            }
        }

        public void CreateReadyToSendPacket(byte[] buffer, out int size)
        {
            WriteBody(buffer, out size, out var payloadChecksum);

            Header.Size = (ushort)(size - PacketHeader.HeaderSize);

            var headerChecksum = Header.CalculateHash32();
            finalChecksum = headerChecksum + payloadChecksum;
            Header.Checksum = headerChecksum + (payloadChecksum ^ issacXor);
            Header.Pack(buffer);
        }

        /// <summary>
        /// The packet as the bytes of its datagram, for NetworkSession to send. The header is left for the send to write.
        /// </summary>
        internal WirePacket ToWirePacket()
        {
            var size = PacketHeader.HeaderSize + (int)(Data?.Length ?? 0);

            foreach (var fragment in Fragments)
                size += fragment.Length;

            var buffer = new byte[size];

            WriteBody(buffer, out _, out var payloadChecksum);

            return new WirePacket(buffer, Header.Flags, payloadChecksum);
        }

        /// <summary>
        /// Writes the optional headers and the fragments to buffer, behind the place of the header
        /// </summary>
        private void WriteBody(byte[] buffer, out int size, out uint payloadChecksum)
        {
            payloadChecksum = 0u;

            int offset = PacketHeader.HeaderSize;

            if (Data != null && Data.Length > 0)
            {
                var body = Data.GetBuffer();
                Buffer.BlockCopy(body, 0, buffer, offset, (int)Data.Length);
                offset += (int)Data.Length;

                payloadChecksum += Hash32.Calculate(body, (int)Data.Length);
            }

            foreach (ServerPacketFragment fragment in Fragments)
                payloadChecksum += fragment.PackAndReturnHash32(buffer, ref offset);

            size = offset;
        }

        public override string ToString()
        {
            var c = Header.HasFlag(PacketHeaderFlags.EncryptedChecksum) ? $" CRC: {finalChecksum} XOR: {issacXor}" : "";
            return $">>> {Header}{c}".TrimEnd();
        }
    }
}
