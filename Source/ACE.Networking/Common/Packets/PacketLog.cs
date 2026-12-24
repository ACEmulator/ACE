using System;
using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;

using Microsoft.Extensions.Logging;

using ACE.Common.Logging;

namespace ACE.Networking.Common.Packets
{
    /// <summary>
    /// Writes datagrams to the log named "Packets" at the debug level, as they are sent and received: the addresses, the header and the bytes.<para />
    /// The log is off unless the logging configuration turns it on. Callers ask <see cref="IsEnabled"/> first, so that a datagram costs one check when it is off.<para />
    /// The bytes of a login request are left out: they hold the account's name and what proves that the client may use it.
    /// </summary>
    public static class PacketLog
    {
        private const int BytesPerLine = 16;

        private static readonly ILogger log = LogManager.GetLogger("Packets");

        public static bool IsEnabled => log.IsEnabled(LogLevel.Debug);

        /// <param name="local">The address of the socket that received the datagram.</param>
        public static void Received(ReadOnlySpan<byte> datagram, SocketAddress from, EndPoint local)
        {
            if (IsEnabled)
                log.LogDebug("Received {Length} bytes [{From} => {To}] {Packet}", datagram.Length, ToEndPoint(from), local, Describe(datagram));
        }

        /// <param name="local">The address of the socket that sends the datagram.</param>
        public static void Sent(ReadOnlySpan<byte> datagram, EndPoint local, SocketAddress to)
        {
            if (IsEnabled)
                log.LogDebug("Sent {Length} bytes [{From} => {To}] {Packet}", datagram.Length, local, ToEndPoint(to), Describe(datagram));
        }

        /// <summary>
        /// The header of a datagram in words, and under it the datagram's bytes, sixteen to a line.
        /// </summary>
        public static string Describe(ReadOnlySpan<byte> datagram)
        {
            var text = new StringBuilder(96 + datagram.Length * 5);
            var withBytes = true;

            if (datagram.Length < WireFormat.HeaderSize)
            {
                text.Append("too short for a header");
            }
            else
            {
                var flags = (PacketHeaderFlags)BinaryPrimitives.ReadUInt32LittleEndian(datagram.Slice(4));

                text.Append("sequence ").Append(BinaryPrimitives.ReadUInt32LittleEndian(datagram));
                text.Append(", flags ").Append(flags);
                text.Append(", checksum ").Append(BinaryPrimitives.ReadUInt32LittleEndian(datagram.Slice(8)).ToString("X8"));
                text.Append(", id ").Append(BinaryPrimitives.ReadUInt16LittleEndian(datagram.Slice(12)));
                text.Append(", time ").Append(BinaryPrimitives.ReadUInt16LittleEndian(datagram.Slice(14)));
                text.Append(", size ").Append(BinaryPrimitives.ReadUInt16LittleEndian(datagram.Slice(16)));
                text.Append(", iteration ").Append(BinaryPrimitives.ReadUInt16LittleEndian(datagram.Slice(18)));

                if ((flags & PacketHeaderFlags.LoginRequest) != 0)
                {
                    text.Append(", bytes left out");
                    withBytes = false;
                }
            }

            for (var offset = 0; withBytes && offset < datagram.Length; offset += BytesPerLine)
            {
                var line = datagram.Slice(offset, Math.Min(BytesPerLine, datagram.Length - offset));

                text.AppendLine().Append(offset.ToString("X4")).Append(' ');

                foreach (var value in line)
                    text.Append(' ').Append(value.ToString("X2"));

                text.Append(' ', 2 + (BytesPerLine - line.Length) * 3);

                foreach (var value in line)
                    text.Append(value >= 0x20 && value < 0x7F ? (char)value : '.');
            }

            return text.ToString();
        }

        private static EndPoint ToEndPoint(SocketAddress address)
        {
            var family = address.Family == AddressFamily.InterNetworkV6 ? IPAddress.IPv6Any : IPAddress.Any;

            return new IPEndPoint(family, 0).Create(address);
        }
    }
}
