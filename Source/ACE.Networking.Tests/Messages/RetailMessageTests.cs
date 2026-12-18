using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Common;
using ACE.Networking.Common.Messages;

namespace ACE.Networking.Tests.Messages
{
    /// <summary>
    /// The library's message definitions against what the retail servers and the retail client sent.
    /// Every message of a kind that has a definition is read by it and written again, and has to come out as it was.<para />
    /// The tests are inconclusive without the captures.
    /// </summary>
    [TestClass]
    public class RetailMessageTests
    {
        /// <summary>
        /// Kinds that retail's servers sent with bytes after the last one that the client reads, and how many.
        /// </summary>
        private static readonly Dictionary<(MessageKind Kind, uint Id), int> BytesThatTheClientNeverReads = new Dictionary<(MessageKind Kind, uint Id), int>
        {
            // Three numbers that look like addresses in the server's own memory: 0x2BAE62F8, 0x2BAE62B8, 0x2BAE6238
            [(MessageKind.GameEvent, (uint)GameEventType.SendClientContractTracker)] = 12,
        };

        private sealed class KindCount
        {
            public string Name;
            public int Count;
            public int Bytes;
            public bool Defined;
        }

        [TestMethod]
        [DataRow("02-01-2017/Asherons-Call-1/pkt_2017-1-29_1485716588_log.pcap")]
        [DataRow("02-01-2017/Asherons-Call-5/pkt_2017-1-31_1485861182_log.pcap")]
        [DataRow("02-01-2017/baron-of-colier-random-last-day/pkt_2017-1-30_1485816047_log.pcap")]
        public void EveryMessageWithADefinition_IsReadAndWrittenAgainAsItWas(string capture)
        {
            var messages = RetailMessages.Read(capture);

            if (messages == null)
                Assert.Inconclusive($"Capture not found: {capture}");

            var kinds = new Dictionary<(bool FromServer, MessageKind Kind, uint Id), KindCount>();
            var failures = new List<string>();
            var checkedCount = 0;

            foreach (var message in messages)
            {
                Assert.IsTrue(MessageHeader.TryReadOpcode(message.Data, out var opcode));

                MessageKind kind;
                uint id;
                int headerSize;
                string name;
                var expectedQueue = -1;

                if (MessageHeader.TryReadGameEvent(message.Data, out _, out _, out var eventType))
                {
                    kind = MessageKind.GameEvent;
                    id = (uint)eventType;
                    headerSize = MessageHeader.GameEventSize;
                    name = eventType.ToString();
                    expectedQueue = (int)MessageHeader.GameEventQueue;
                }
                else if (MessageHeader.TryReadGameAction(message.Data, out _, out var actionType))
                {
                    kind = MessageKind.GameAction;
                    id = (uint)actionType;
                    headerSize = MessageHeader.GameActionSize;
                    name = actionType.ToString();
                    expectedQueue = (int)MessageHeader.GameActionQueue;
                }
                else
                {
                    kind = MessageKind.Message;
                    id = (uint)opcode;
                    headerSize = MessageHeader.Size;
                    name = opcode.ToString();
                }

                var definition = MessageDefinitions.Find(kind, id, message.FromServer);

                if (!kinds.TryGetValue((message.FromServer, kind, id), out var count))
                    kinds[(message.FromServer, kind, id)] = count = new KindCount { Name = name, Defined = definition != null };

                count.Count++;
                count.Bytes += message.Data.Length;

                if (definition == null)
                    continue;

                checkedCount++;

                if (definition.Kind == MessageKind.Message)
                    expectedQueue = (int)(GameMessageGroup)definition.Type.GetProperty("Queue").GetValue(null);

                var where = $"{(message.FromServer ? "server" : "client")} {kind} {name}, {message.Data.Length} bytes";

                if (message.Queue != expectedQueue)
                    failures.Add($"{where}: sent in queue {message.Queue}, and the definition says {expectedQueue}");

                var fields = message.Data.AsSpan(headerSize);

                if (BytesThatTheClientNeverReads.TryGetValue((kind, id), out var unread))
                    fields = fields.Slice(0, fields.Length - unread);

                if (!definition.TryRewrite(fields, out var rewritten, out var read, out _, out _))
                {
                    failures.Add($"{where}: not read");

                    continue;
                }

                if (read != fields.Length)
                    failures.Add($"{where}: {read} of {fields.Length} bytes read, leaving {Convert.ToHexString(fields.Slice(read, Math.Min(24, fields.Length - read)))}");
                else if (!fields.SequenceEqual(rewritten) && !IsASquelchListOfRetailsOtherSize(kind, id, fields, rewritten))
                    failures.Add($"{where}: {DescribeDifference(fields, rewritten)}");
            }

            Console.WriteLine($"{capture}: {messages.Count} messages, {checkedCount} of them of a kind with a definition");

            foreach (var group in kinds.GroupBy(entry => (entry.Key.FromServer, entry.Key.Kind)).OrderBy(group => group.Key.FromServer).ThenBy(group => group.Key.Kind))
            {
                var defined = group.Where(entry => entry.Value.Defined).ToList();
                var missing = group.Where(entry => !entry.Value.Defined).OrderByDescending(entry => entry.Value.Count).ToList();

                Console.WriteLine($"  from the {(group.Key.FromServer ? "server" : "client")}, {group.Key.Kind}: {defined.Count} kinds with a definition ({defined.Sum(entry => entry.Value.Count)} messages), "
                    + $"{missing.Count} without ({missing.Sum(entry => entry.Value.Count)} messages)");

                if (missing.Count != 0)
                    Console.WriteLine("    without: " + string.Join(", ", missing.Select(entry => $"{entry.Value.Name} {entry.Value.Count}")));
            }

            foreach (var failure in failures.Take(40))
                Console.WriteLine("  FAILED " + (failure.Length > 400 ? failure.Substring(0, 400) + "..." : failure));

            Assert.IsEmpty(failures, $"{failures.Count} messages were not read and written again as they were.");
        }

        /// <summary>
        /// Retail's servers sent a squelch list's table of characters with 32 buckets in two lists of three and with 128 in the others.
        /// The library writes 32, as today's server does, so a list with 128 comes out with that one number changed.
        /// </summary>
        private static bool IsASquelchListOfRetailsOtherSize(MessageKind kind, uint id, ReadOnlySpan<byte> was, ReadOnlySpan<byte> now)
        {
            // Behind the empty table of accounts (4 bytes) and the number of characters (2)
            const int BucketsAt = 6;

            if (kind != MessageKind.GameEvent || id != (uint)GameEventType.SetSquelchDB || was.Length != now.Length || was.Length < BucketsAt + 2)
                return false;

            return BinaryPrimitives.ReadUInt16LittleEndian(was.Slice(BucketsAt)) == 128
                && was.Slice(0, BucketsAt).SequenceEqual(now.Slice(0, BucketsAt))
                && was.Slice(BucketsAt + 2).SequenceEqual(now.Slice(BucketsAt + 2));
        }

        /// <summary>
        /// Where the bytes written differ from the bytes read, with what led up to it.
        /// </summary>
        private static string DescribeDifference(ReadOnlySpan<byte> was, ReadOnlySpan<byte> now)
        {
            var at = was.CommonPrefixLength(now);
            var from = Math.Max(0, at - 32);

            return $"written again as {now.Length} bytes, differing from byte {at}: after {Convert.ToHexString(was.Slice(from, at - from))}"
                + $" was {Convert.ToHexString(was.Slice(at, Math.Min(24, was.Length - at)))}, now {Convert.ToHexString(now.Slice(at, Math.Min(24, now.Length - at)))}";
        }
    }
}
