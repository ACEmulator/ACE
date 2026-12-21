using System;
using System.Collections.Generic;
using System.IO;

using ACE.Networking.Common.Connection;
using ACE.Networking.Common.Packets;
using ACE.Networking.Tests.Packets;

namespace ACE.Networking.Tests.Messages
{
    internal sealed class RetailMessage
    {
        public bool FromServer { get; init; }

        public int Queue { get; init; }

        public byte[] Data { get; init; }
    }

    /// <summary>
    /// The messages of a retail capture: each packet taken once, and its fragments put together.
    /// The captures aren't in the repository. They are looked for in a "resources" folder beside it.
    /// </summary>
    internal static class RetailMessages
    {
        private sealed class Connection
        {
            public InboundSequenceTracker FromServer;
            public InboundSequenceTracker FromClient;
            public readonly FragmentAssembler ServerMessages = new FragmentAssembler(ushort.MaxValue, int.MaxValue);
            public readonly FragmentAssembler ClientMessages = new FragmentAssembler(ushort.MaxValue, int.MaxValue);
        }

        /// <returns>Null when the capture isn't there.</returns>
        public static List<RetailMessage> Read(string capture)
        {
            var path = Find(capture);

            if (path == null)
                return null;

            var messages = new List<RetailMessage>();

            // Keyed by the server's main port. Its second port is the next one up.
            var connections = new Dictionary<int, Connection>();

            foreach (var datagram in PcapReader.Read(path))
            {
                var fromServer = IsServerPort(datagram.SourcePort);

                if (fromServer == IsServerPort(datagram.DestinationPort) || !InboundPacket.TryParse(datagram.Payload, out var packet))
                    continue;

                var port = (fromServer ? datagram.SourcePort : datagram.DestinationPort) & ~1;

                if (packet.Has(PacketHeaderFlags.ConnectRequest))
                {
                    var connectRequest = ConnectRequestHeader.Read(packet.ConnectRequest);

                    connections[port] = new Connection
                    {
                        FromServer = new InboundSequenceTracker(connectRequest.ServerSeed, InboundSequenceTracker.RetailMaxSequenceGap, InboundSequenceTracker.RetailMaxMissing),
                        FromClient = new InboundSequenceTracker(connectRequest.ClientSeed, InboundSequenceTracker.RetailMaxSequenceGap, InboundSequenceTracker.RetailMaxMissing),
                    };
                }

                if (!connections.TryGetValue(port, out var connection))
                    continue;

                var tracker = fromServer ? connection.FromServer : connection.FromClient;

                if (!packet.Has(PacketHeaderFlags.EncryptedChecksum))
                {
                    if (packet.Sequence != 0)
                        tracker.Accept(packet.Sequence, encrypted: false);

                    continue;
                }

                // A second copy of a packet has no key left, and its fragments count once
                if (!tracker.TryPeekKey(packet.Sequence, out var key) || key != packet.ChecksumKey)
                    continue;

                tracker.Accept(packet.Sequence, encrypted: true);

                var assembler = fromServer ? connection.ServerMessages : connection.ClientMessages;

                foreach (var fragment in packet.GetFragments())
                {
                    if (assembler.Add(fragment, out var message) == FragmentResult.Complete)
                        messages.Add(new RetailMessage { FromServer = fromServer, Queue = fragment.Queue, Data = message.ToArray() });
                }
            }

            return messages;
        }

        private static bool IsServerPort(ushort port)
        {
            return port >= 9000 && port <= 9100;
        }

        private static string Find(string relativePath)
        {
            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
            {
                var path = Path.Combine(directory.FullName, "resources", "Logs Unpacked", relativePath);

                if (File.Exists(path))
                    return path;
            }

            return null;
        }
    }
}
