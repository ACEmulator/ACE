using System;
using System.Collections.Generic;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Common.Connection;
using ACE.Networking.Common.Packets;

namespace ACE.Networking.Tests.Connection
{
    [TestClass]
    public class FragmentAssemblerTests
    {
        private const int Full = WireFormat.MaxFragmentDataSize;

        // The retail client's own blob id, and the one that ACE gives every message: ephemeral, with the ordering stamp 0
        private const uint ClientId = 0x03000000;
        private const uint Ephemeral = 0x80000000;

        [TestMethod]
        public void ASingleFragment_IsItsMessage()
        {
            var assembler = NewAssembler();
            var data = Bytes(1, 50);
            var fragment = Fragment(sequence: 7, ClientId, count: 1, index: 0, data);

            Assert.AreEqual(FragmentResult.Complete, assembler.Add(new InboundFragment(fragment), out var message));
            Assert.IsTrue(message.SequenceEqual(data));

            // It is the fragment's own data, not a copy
            Assert.IsTrue(message.Overlaps(fragment));
            Assert.AreEqual(0, assembler.PartialCount);
            Assert.AreEqual(0, assembler.HeldFragments);
        }

        [TestMethod]
        [DataRow(3 * Full + 100)]
        [DataRow(2 * Full)]
        [DataRow(Full + 1)]
        [DataRow(9 * Full + Full - 1)]
        public void Fragments_InAnyOrder_GiveTheMessage(int length)
        {
            var random = new Random(length);
            var assembler = NewAssembler();

            for (var round = 0; round < 50; round++)
            {
                var data = Bytes(random, length);
                var fragments = Split((uint)(100 + round), ClientId, data);

                // In order, backwards, then any order
                if (round == 1)
                    fragments.Reverse();
                else if (round > 1)
                    Shuffle(random, fragments);

                for (var i = 0; i < fragments.Count; i++)
                {
                    var result = assembler.Add(new InboundFragment(fragments[i]), out var message);

                    if (i < fragments.Count - 1)
                    {
                        Assert.AreEqual(FragmentResult.Incomplete, result);
                        Assert.AreEqual(0, message.Length);
                        Assert.AreEqual(1, assembler.PartialCount);
                        Assert.AreEqual(fragments.Count, assembler.HeldFragments);
                    }
                    else
                    {
                        Assert.AreEqual(FragmentResult.Complete, result);
                        Assert.IsTrue(message.SequenceEqual(data), $"Round {round}");
                        Assert.AreEqual(0, assembler.PartialCount);
                        Assert.AreEqual(0, assembler.HeldFragments);
                    }
                }
            }
        }

        [TestMethod]
        public void FragmentsThatDoNotFit_AreIgnored()
        {
            var assembler = NewAssembler();
            var data = Bytes(1, 2 * Full + 10);
            var fragments = Split(sequence: 7, ClientId, data);

            Assert.AreEqual(FragmentResult.Ignored, Add(assembler, Fragment(7, ClientId, count: 0, index: 0, Bytes(1, 10))));
            Assert.AreEqual(FragmentResult.Ignored, Add(assembler, Fragment(7, ClientId, count: 3, index: 3, Bytes(1, 10))));

            // A fragment that is not the last, and not full
            Assert.AreEqual(FragmentResult.Ignored, Add(assembler, Fragment(7, ClientId, count: 3, index: 0, Bytes(1, Full - 1))));
            Assert.AreEqual(0, assembler.PartialCount);

            Assert.AreEqual(FragmentResult.Incomplete, Add(assembler, fragments[0]));

            // The same one again, and one that says the message has another number of fragments
            Assert.AreEqual(FragmentResult.Ignored, Add(assembler, fragments[0]));
            Assert.AreEqual(FragmentResult.Ignored, Add(assembler, Fragment(7, ClientId, count: 4, index: 1, Bytes(1, Full))));

            Assert.AreEqual(FragmentResult.Incomplete, Add(assembler, fragments[2]));
            Assert.AreEqual(FragmentResult.Complete, assembler.Add(new InboundFragment(fragments[1]), out var message));
            Assert.IsTrue(message.SequenceEqual(data));
        }

        [TestMethod]
        public void MessagesThatArriveTogether_DoNotMix()
        {
            var random = new Random(77);
            var assembler = NewAssembler();

            for (var round = 0; round < 200; round++)
            {
                var messages = new Dictionary<uint, byte[]>();
                var fragments = new List<byte[]>();

                for (var sequence = 1u; sequence <= 5; sequence++)
                {
                    var data = Bytes(random, random.Next(Full + 1, 6 * Full));

                    messages.Add(sequence, data);
                    fragments.AddRange(Split(sequence, ClientId, data));
                }

                Shuffle(random, fragments);

                var completed = 0;

                foreach (var bytes in fragments)
                {
                    var fragment = new InboundFragment(bytes);

                    if (assembler.Add(fragment, out var message) != FragmentResult.Complete)
                        continue;

                    completed++;

                    Assert.IsTrue(message.SequenceEqual(messages[fragment.Sequence]), $"Round {round}, message {fragment.Sequence}");
                }

                Assert.AreEqual(messages.Count, completed);
                Assert.AreEqual(0, assembler.PartialCount);
                Assert.AreEqual(0, assembler.HeldFragments);
            }
        }

        /// <summary>
        /// A message that is not ephemeral is known by its whole blob id, so two ordering stamps are two messages.
        /// </summary>
        [TestMethod]
        public void OrderingStamps_OfMessagesThatAreNotEphemeral_AreTwoMessages()
        {
            var assembler = NewAssembler();
            var first = Bytes(1, Full + 10);
            var second = Bytes(9, Full + 20);

            Assert.AreEqual(FragmentResult.Incomplete, Add(assembler, Split(7, ClientId | 5, first)[0]));
            Assert.AreEqual(FragmentResult.Incomplete, Add(assembler, Split(7, ClientId | 6, second)[0]));
            Assert.AreEqual(2, assembler.PartialCount);

            Assert.AreEqual(FragmentResult.Complete, assembler.Add(new InboundFragment(Split(7, ClientId | 6, second)[1]), out var message));
            Assert.IsTrue(message.SequenceEqual(second));

            Assert.AreEqual(FragmentResult.Complete, assembler.Add(new InboundFragment(Split(7, ClientId | 5, first)[1]), out message));
            Assert.IsTrue(message.SequenceEqual(first));
        }

        /// <summary>
        /// An ephemeral message is known by its sequence without the ordering stamp.<para />
        /// As decompiled, retail replaces the stored message only when the stored stamp is the newer one, and otherwise drops the fragment.
        /// </summary>
        [TestMethod]
        public void OrderingStamps_OfEphemeralMessages_FollowRetail()
        {
            var assembler = NewAssembler();
            var stored = Bytes(1, Full + 10);
            var newer = Bytes(9, Full + 20);
            var older = Bytes(17, Full + 30);

            Assert.AreEqual(FragmentResult.Incomplete, Add(assembler, Split(7, Ephemeral | 5, stored)[0]));

            // The incoming stamp is the newer one: the fragment is dropped
            Assert.AreEqual(FragmentResult.Ignored, Add(assembler, Split(7, Ephemeral | 6, newer)[0]));
            Assert.AreEqual(1, assembler.PartialCount);

            // The stored stamp is the newer one: the stored message is replaced
            Assert.AreEqual(FragmentResult.Incomplete, Add(assembler, Split(7, Ephemeral | 4, older)[0]));
            Assert.AreEqual(1, assembler.PartialCount);
            Assert.AreEqual(2, assembler.HeldFragments);

            Assert.AreEqual(FragmentResult.Complete, assembler.Add(new InboundFragment(Split(7, Ephemeral | 4, older)[1]), out var message));
            Assert.IsTrue(message.SequenceEqual(older));
        }

        [TestMethod]
        public void AMessageOverALimit_IsNotStarted()
        {
            var assembler = new FragmentAssembler(maxMessageFragments: 4, maxHeldFragments: 6);

            Assert.AreEqual(FragmentResult.OverLimit, Add(assembler, Fragment(1, ClientId, count: 5, index: 0, Bytes(1, Full))));
            Assert.AreEqual(0, assembler.PartialCount);

            var first = Bytes(1, 3 * Full + 10);
            var second = Bytes(9, 2 * Full + 10);

            Assert.AreEqual(FragmentResult.Incomplete, Add(assembler, Split(2, ClientId, first)[0]));
            Assert.AreEqual(4, assembler.HeldFragments);

            // 4 held and 3 more would be over 6
            Assert.AreEqual(FragmentResult.OverLimit, Add(assembler, Split(3, ClientId, second)[0]));
            Assert.AreEqual(1, assembler.PartialCount);

            // A message of one fragment is never held
            Assert.AreEqual(FragmentResult.Complete, Add(assembler, Fragment(4, ClientId, count: 1, index: 0, Bytes(1, 10))));

            foreach (var fragment in Split(2, ClientId, first).GetRange(1, 3))
                Add(assembler, fragment);

            Assert.AreEqual(0, assembler.HeldFragments);

            // Now there is room
            Assert.AreEqual(FragmentResult.Incomplete, Add(assembler, Split(3, ClientId, second)[0]));
        }

        [TestMethod]
        public void Clear_ForgetsTheMessagesThatWereWaiting()
        {
            var assembler = NewAssembler();
            var data = Bytes(1, Full + 10);
            var fragments = Split(7, ClientId, data);

            Add(assembler, fragments[0]);
            Add(assembler, Split(8, ClientId, data)[1]);

            Assert.AreEqual(2, assembler.PartialCount);

            assembler.Clear();

            Assert.AreEqual(0, assembler.PartialCount);
            Assert.AreEqual(0, assembler.HeldFragments);

            // What was there is gone, so the second half alone completes nothing
            Assert.AreEqual(FragmentResult.Incomplete, Add(assembler, fragments[1]));
            Assert.AreEqual(FragmentResult.Complete, assembler.Add(new InboundFragment(fragments[0]), out var message));
            Assert.IsTrue(message.SequenceEqual(data));
        }

        /// <summary>
        /// The buffers come from a pool and go back to it, so a connection that receives large messages takes no memory from the heap for them.
        /// </summary>
        [TestMethod]
        public void MessagesOfSeveralFragments_AllocateNothingOnceTheirBuffersExist()
        {
            var assembler = NewAssembler();
            var fragments = Split(7, ClientId, Bytes(1, 2 * Full + 10));

            // A few before the measurement: the first buffer goes back to the pool only with the call after it
            for (var i = 0; i < 3; i++)
                Assert.AreEqual(2 * Full + 10, Assemble(assembler, fragments));

            var before = GC.GetAllocatedBytesForCurrentThread();
            var length = 0;

            for (var i = 0; i < 1000; i++)
                length += Assemble(assembler, fragments);

            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.AreEqual(0L, allocated);
            Assert.AreEqual(1000 * (2 * Full + 10), length);
        }

        private static int Assemble(FragmentAssembler assembler, List<byte[]> fragments)
        {
            var length = 0;

            for (var i = 0; i < fragments.Count; i++)
            {
                if (assembler.Add(new InboundFragment(fragments[i]), out var message) == FragmentResult.Complete)
                    length += message.Length;
            }

            return length;
        }

        private static FragmentAssembler NewAssembler()
        {
            return new FragmentAssembler(ushort.MaxValue, int.MaxValue);
        }

        private static FragmentResult Add(FragmentAssembler assembler, byte[] fragment)
        {
            return assembler.Add(new InboundFragment(fragment), out _);
        }

        /// <summary>
        /// The fragments of a message, as a sender makes them: full ones, and the rest in the last.
        /// </summary>
        private static List<byte[]> Split(uint sequence, uint id, byte[] data)
        {
            var count = (data.Length + Full - 1) / Full;
            var fragments = new List<byte[]>();

            for (var index = 0; index < count; index++)
            {
                var start = index * Full;

                fragments.Add(Fragment(sequence, id, (ushort)count, (ushort)index, data.AsSpan(start, Math.Min(Full, data.Length - start)).ToArray()));
            }

            return fragments;
        }

        /// <summary>
        /// One whole fragment, as it sits in a packet
        /// </summary>
        private static byte[] Fragment(uint sequence, uint id, ushort count, ushort index, byte[] data)
        {
            var buffer = new byte[WireFormat.MaxDatagramSize];
            var writer = new PacketWriter(buffer);

            writer.WriteFragment(sequence, id, count, index, queue: 5, data);

            return writer.Fragments.ToArray();
        }

        private static void Shuffle(Random random, List<byte[]> list)
        {
            for (var i = list.Count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);

                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private static byte[] Bytes(Random random, int length)
        {
            var bytes = new byte[length];
            random.NextBytes(bytes);

            return bytes;
        }

        private static byte[] Bytes(byte first, int length)
        {
            var bytes = new byte[length];

            for (var i = 0; i < length; i++)
                bytes[i] = (byte)(first + i);

            return bytes;
        }
    }
}
