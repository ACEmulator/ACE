using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Common.Connection;
using ACE.Networking.Common.Packets;
using ACE.Server.Network;

namespace ACE.Server.Tests.Network
{
    /// <summary>
    /// The fragment assembler of ACE.Networking beside the server's own reading of the same packets, before the server moves over to it.
    /// </summary>
    [TestClass]
    public class NetworkingLibraryAssemblerTests
    {
        /// <summary>
        /// The server's MessageBuffer is internal. What it does is written out here: the data of a message's fragments, in the order of their indexes.
        /// </summary>
        [TestMethod]
        public void TheLibraryAssemblesTheMessageThatTheServerAssembles()
        {
            var random = new Random(448);
            var buffer = new byte[WireFormat.MaxDatagramSize];
            var assembler = new FragmentAssembler(ushort.MaxValue, int.MaxValue);

            for (var round = 0; round < 500; round++)
            {
                var data = new byte[random.Next(8) == 0 ? WireFormat.MaxFragmentDataSize * random.Next(2, 6) : random.Next(WireFormat.MaxFragmentDataSize + 1, 5000)];
                random.NextBytes(data);

                var count = (data.Length + WireFormat.MaxFragmentDataSize - 1) / WireFormat.MaxFragmentDataSize;
                var order = Enumerable.Range(0, count).OrderBy(_ => random.Next()).ToList();

                var serverFragments = new List<ClientPacketFragment>();
                byte[] assembled = null;

                foreach (var index in order)
                {
                    var start = index * WireFormat.MaxFragmentDataSize;

                    // Each fragment in a packet of its own, as a client sends the fragments of a large message
                    var writer = new PacketWriter(buffer);
                    writer.WriteFragment((uint)round + 2, 0x03000000, (ushort)count, (ushort)index, queue: 3, data.AsSpan(start, Math.Min(WireFormat.MaxFragmentDataSize, data.Length - start)));
                    var length = writer.Finish((uint)random.Next(), id: 80, time: 4, iteration: 2);

                    var serverPacket = new ClientPacket();

                    Assert.IsTrue(serverPacket.Unpack(buffer, length), $"Round {round}");
                    Assert.HasCount(1, serverPacket.Fragments);

                    serverFragments.Add((ClientPacketFragment)serverPacket.Fragments[0]);

                    Assert.IsTrue(InboundPacket.TryParse(buffer.AsSpan(0, length), out var packet), $"Round {round}");

                    foreach (var fragment in packet.GetFragments())
                    {
                        Assert.IsNull(assembled, $"Round {round}");

                        if (assembler.Add(fragment, out var message) == FragmentResult.Complete)
                            assembled = message.ToArray();
                    }

                    // Complete with the last fragment to arrive, and not before
                    Assert.AreEqual(serverFragments.Count == count, assembled != null, $"Round {round}");
                }

                var expected = serverFragments.OrderBy(fragment => fragment.Header.Index).SelectMany(fragment => fragment.Data).ToArray();

                CollectionAssert.AreEqual(expected, assembled, $"Round {round}");
                CollectionAssert.AreEqual(data, assembled, $"Round {round}");
            }

            Assert.AreEqual(0, assembler.PartialCount);
        }
    }
}
