using System;
using System.Linq;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Networking.Common.Messages;
using ACE.Networking.Common.Messages.GameEvents;
using ACE.Networking.Common.Messages.GameMessages;
using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Tests.Messages
{
    [TestClass]
    public class StructureTests
    {
        [TestMethod]
        public void AList_IsItsCount_ThenItsEntries()
        {
            var contents = new[] { new ContentProfile(0x80000001, ContainerType.Container), new ContentProfile(0x80000002, ContainerType.NonContainer) };
            var written = Write(new GameEventViewContents(0x50000001, contents));

            Assert.HasCount(4 + 4 + 2 * 8, written);
            Assert.AreEqual(2u, BitConverter.ToUInt32(written, 4));

            var reader = new MessageReader(written);

            Assert.IsTrue(GameEventViewContents.TryRead(ref reader, out var back));
            Assert.AreEqual(0x50000001u, back.ContainerId);
            CollectionAssert.AreEqual(contents, back.Contents.ToArray());
        }

        [TestMethod]
        public void AList_ThatIsNull_IsWrittenAsEmpty_AndReadAsEmpty()
        {
            var written = Write(new GameEventViewContents(0x50000001, null));

            Assert.HasCount(8, written);

            var reader = new MessageReader(written);

            Assert.IsTrue(GameEventViewContents.TryRead(ref reader, out var back));
            Assert.IsNotNull(back.Contents);
            Assert.IsEmpty(back.Contents);
        }

        [TestMethod]
        public void AList_WithACountThatTheMessageCannotHold_IsRefused()
        {
            var written = Write(new GameEventViewContents(0x50000001, new[] { new ContentProfile(1, ContainerType.Container) }));

            // One entry is there, and the count says two, then four thousand million
            foreach (var count in new[] { 2u, 0xFFFFFFFFu })
            {
                BitConverter.TryWriteBytes(written.AsSpan(4), count);

                var reader = new MessageReader(written);

                Assert.IsFalse(GameEventViewContents.TryRead(ref reader, out _), count.ToString());
            }
        }

        [TestMethod]
        public void AnEnchantment_SendsItsSetOnlyWhenItHasOne()
        {
            var without = new Enchantment(2053, 1, SpellCategory.StrengthRaising, 300, -12.5, 1800, 0x50000001, 0, 0, 0, EnchantmentTypeFlags.Attribute | EnchantmentTypeFlags.Additive, 1, 35, null);
            var with = without with { SpellSetId = 14 };

            var written = Write(new GameEventMagicUpdateEnchantment(without));

            Assert.HasCount(60, written);
            Assert.AreEqual(0, BitConverter.ToUInt16(written, 6));
            Assert.AreEqual(without, Read(written).Enchantment);

            written = Write(new GameEventMagicUpdateEnchantment(with));

            Assert.HasCount(64, written);
            Assert.AreEqual(1, BitConverter.ToUInt16(written, 6));
            Assert.AreEqual(14u, BitConverter.ToUInt32(written, 60));
            Assert.AreEqual(with, Read(written).Enchantment);

            // The set is said to be there and isn't
            var reader = new MessageReader(written.AsSpan(0, 60));

            Assert.IsFalse(GameEventMagicUpdateEnchantment.TryRead(ref reader, out _));
        }

        [TestMethod]
        public void DatIterations_EndWhereTheirNumbersAddUpToTheirCount()
        {
            // Every iteration from 1 to 982 is one run: its length, negated, then its first number
            var whole = DatIterationList.UpTo(1, 2, 982);

            CollectionAssert.AreEqual(new[] { -982, 1 }, whole.Set.ToArray());

            // A run of 3 from 1, then 7 and 9 alone: 5 iterations in 4 numbers
            var mixed = new DatIterationList(0, 1, 5, new[] { -3, 1, 7, 9 });
            var none = DatIterationList.UpTo(1, 3, 0);

            var writer = new MessageWriter(new byte[128]);

            whole.Write(ref writer);
            mixed.Write(ref writer);
            none.Write(ref writer);
            writer.WriteUInt32(0xAABBCCDD);

            Assert.AreEqual(12 + 8 + 12 + 16 + 12 + 4, writer.Length);

            var reader = new MessageReader(writer.WrittenSpan);

            foreach (var expected in new[] { whole, mixed, none })
            {
                var back = DatIterationList.Read(ref reader);

                Assert.AreEqual(expected with { Set = null }, back with { Set = null });
                CollectionAssert.AreEqual(expected.Set.ToArray(), back.Set.ToArray());
            }

            // What follows the three is where it should be
            Assert.AreEqual(0xAABBCCDD, reader.ReadUInt32());
            Assert.IsFalse(reader.Failed);
        }

        [TestMethod]
        [DataRow(new[] { 0, 1, 5, -3, 1, 7 }, DisplayName = "It ends before its count")]
        [DataRow(new[] { 0, 1, 2, -5, 1 }, DisplayName = "A run goes past its count")]
        [DataRow(new[] { 0, 1, -1 }, DisplayName = "Its count is negative")]
        [DataRow(new[] { 0, 1, 1, int.MinValue, 1 }, DisplayName = "A run of the longest length")]
        public void DatIterations_ThatDoNotAddUp_AreRefused(int[] numbers)
        {
            var writer = new MessageWriter(new byte[64]);

            foreach (var number in numbers)
                writer.WriteInt32(number);

            var reader = new MessageReader(writer.WrittenSpan);

            DatIterationList.Read(ref reader);

            Assert.IsTrue(reader.Failed);
        }

        [TestMethod]
        public void ATable_IsItsCountAndItsBuckets_ThenItsEntriesAsGiven()
        {
            var ints = new[] { new IntPropertyValue(PropertyInt.ItemType, 1), new IntPropertyValue(PropertyInt.EncumbranceVal, 250), new IntPropertyValue(PropertyInt.Value, 1000) };
            var written = Write(new GameEventIdentifyObjectResponse { ObjectId = 0x80000001, Success = true, Ints = ints });

            // The id, the flags and the success, the table's header, and three entries of 8 bytes
            Assert.HasCount(12 + 4 + 24, written);
            Assert.AreEqual((uint)IdentifyResponseFlags.IntStatsTable, BitConverter.ToUInt32(written, 4));
            Assert.AreEqual(3, BitConverter.ToUInt16(written, 12));
            Assert.AreEqual(16, BitConverter.ToUInt16(written, 14));
            Assert.AreEqual((uint)PropertyInt.ItemType, BitConverter.ToUInt32(written, 16));

            var reader = new MessageReader(written);

            Assert.IsTrue(GameEventIdentifyObjectResponse.TryRead(ref reader, out var back));
            Assert.IsTrue(back.Success);
            CollectionAssert.AreEqual(ints, back.Ints.ToArray());
            Assert.IsNull(back.Bools);
            Assert.IsNull(back.Creature);

            // A count that the message can't hold
            BitConverter.TryWriteBytes(written.AsSpan(12), (ushort)4);

            reader = new MessageReader(written);

            Assert.IsFalse(GameEventIdentifyObjectResponse.TryRead(ref reader, out _));
        }

        [TestMethod]
        public void ATable_CanBeSortedAsRetailSentIt()
        {
            // With 16 buckets: 1 and 17 fall in bucket 1, 5 in bucket 5, 16 and 32 in bucket 0
            var ints = new[] { 17u, 5u, 32u, 1u, 16u }.Select(key => new IntPropertyValue((PropertyInt)key, 0)).ToArray();

            TableOrder.Sort<IntPropertyValue>(ints, 16);

            CollectionAssert.AreEqual(new uint[] { 16, 32, 1, 17, 5 }, ints.Select(entry => entry.Key).ToArray());

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => TableOrder.Sort<IntPropertyValue>(ints, 0));
        }

        [TestMethod]
        public void EachPart_OfAnAppraisal_HasItsOwnFlag_AndComesBackAlone()
        {
            var optional = typeof(GameEventIdentifyObjectResponse).GetProperties()
                .Where(property => property.CanWrite && (!property.PropertyType.IsValueType || Nullable.GetUnderlyingType(property.PropertyType) != null))
                .ToArray();

            // Every flag of the response has its part
            Assert.HasCount(Enum.GetValues<IdentifyResponseFlags>().Count(flag => flag != IdentifyResponseFlags.None), optional);

            foreach (var property in optional)
            {
                object boxed = new GameEventIdentifyObjectResponse { ObjectId = 0x80000001 };

                property.SetValue(boxed, MessageDefinitions.CreateSample(property.PropertyType));

                var written = Write((GameEventIdentifyObjectResponse)boxed);

                Assert.AreEqual(1, System.Numerics.BitOperations.PopCount(BitConverter.ToUInt32(written, 4)), property.Name);

                var reader = new MessageReader(written);

                Assert.IsTrue(GameEventIdentifyObjectResponse.TryRead(ref reader, out var back), property.Name);
                Assert.AreEqual(0, reader.Remaining, property.Name);

                foreach (var other in optional)
                    Assert.AreEqual(other == property, other.GetValue(back) != null, $"{other.Name}, when {property.Name} is set");

                Assert.AreEqual(Convert.ToHexString(written), Convert.ToHexString(Write(back)), property.Name);
            }
        }

        [TestMethod]
        public void ACreatureProfile_SendsItsAttributesAndItsHighlightOnlyWhenItHasThem()
        {
            var attributes = new CreatureAttributes(100, 110, 120, 130, 140, 150, 200, 300, 210, 310);
            var highlight = new AttributeHighlight(AttributeMask.Strength | AttributeMask.Health, AttributeMask.Strength);

            var cases = new (CreatureProfile Profile, uint Flags, int Size)[]
            {
                (new CreatureProfile(50, 60, null, null), 0, 12),
                (new CreatureProfile(50, 60, attributes, null), 8, 52),
                (new CreatureProfile(50, 60, null, highlight), 1, 16),
                (new CreatureProfile(50, 60, attributes, highlight), 9, 56),
            };

            foreach (var (profile, flags, size) in cases)
            {
                var writer = new MessageWriter(new byte[64]);

                profile.Write(ref writer);

                Assert.AreEqual(size, writer.Length);
                Assert.AreEqual(flags, BitConverter.ToUInt32(writer.WrittenSpan));

                var reader = new MessageReader(writer.WrittenSpan);

                Assert.AreEqual(profile, CreatureProfile.Read(ref reader));
                Assert.IsFalse(reader.Failed);
            }
        }

        [TestMethod]
        public void TurbineChat_FromTheServer_IsAnEventOrAResponse()
        {
            var said = new GameMessageTurbineChat
            {
                TargetType = 1, TargetId = 0x000B00B5, TransportType = 1, TransportId = 0x000B00B5,
                Event = new TurbineChatEvent(2, "Sender", "Hello", 0x50000001, 0, ChatType.General),
            };

            var written = Write(said);

            // Nine numbers, the room, two texts with a byte of count each, the size of the rest and the rest
            Assert.HasCount(36 + 4 + 13 + 11 + 4 + 12, written);

            // Each size is of what follows it, and an event says 1 for its kind
            Assert.AreEqual((uint)written.Length - 4, BitConverter.ToUInt32(written, 0));
            Assert.AreEqual((uint)ChatNetworkBlobType.NETBLOB_EVENT_BINARY, BitConverter.ToUInt32(written, 4));
            Assert.AreEqual(1u, BitConverter.ToUInt32(written, 8));
            Assert.AreEqual((uint)written.Length - 36, BitConverter.ToUInt32(written, 32));

            var reader = new MessageReader(written);

            Assert.IsTrue(GameMessageTurbineChat.TryRead(ref reader, out var back));
            Assert.AreEqual(0, reader.Remaining);
            Assert.AreEqual(said with { DispatchType = ChatNetworkBlobDispatchType.ASYNCMETHOD_SENDTOROOMBYNAME }, back);

            // The server of today writes both sizes 8 too large, and is read all the same
            BitConverter.TryWriteBytes(written.AsSpan(0), (uint)written.Length + 4);
            BitConverter.TryWriteBytes(written.AsSpan(32), (uint)written.Length - 28);

            reader = new MessageReader(written);

            Assert.IsTrue(GameMessageTurbineChat.TryRead(ref reader, out back));
            Assert.AreEqual("Hello", back.Event.Value.Text);

            var answered = new GameMessageTurbineChat
            {
                DispatchType = ChatNetworkBlobDispatchType.ASYNCMETHOD_SENDTOROOMBYID, TargetType = 1, TransportType = 1,
                Response = new TurbineChatResponse(7, 2, 2, 0),
            };

            written = Write(answered);

            Assert.HasCount(36 + 16, written);
            Assert.AreEqual((uint)ChatNetworkBlobType.NETBLOB_RESPONSE_BINARY, BitConverter.ToUInt32(written, 4));

            reader = new MessageReader(written);

            Assert.IsTrue(GameMessageTurbineChat.TryRead(ref reader, out back));
            Assert.AreEqual(answered, back);

            // A request is not what a server sends
            BitConverter.TryWriteBytes(written.AsSpan(4), (uint)ChatNetworkBlobType.NETBLOB_REQUEST_BINARY);

            reader = new MessageReader(written);

            Assert.IsFalse(GameMessageTurbineChat.TryRead(ref reader, out _));

            Assert.ThrowsExactly<InvalidOperationException>(() => Write(default(GameMessageTurbineChat)));
        }

        [TestMethod]
        public void TurbineChat_FromTheClient_NamesItsRoomByIdOrByName()
        {
            var byId = new GameMessageTurbineChatRequest { TargetType = 1, ContextId = 3, RoomId = 2, Text = "Hello", SenderId = 0x50000001, ChatType = ChatType.General };
            var written = Write(byId);

            Assert.HasCount(36 + 12 + 4 + 11 + 4 + 12, written);
            Assert.AreEqual((uint)ChatNetworkBlobType.NETBLOB_REQUEST_BINARY, BitConverter.ToUInt32(written, 4));

            // The way that the room is named, three times
            Assert.AreEqual(2u, BitConverter.ToUInt32(written, 8));
            Assert.AreEqual(2u, BitConverter.ToUInt32(written, 40));
            Assert.AreEqual(2u, BitConverter.ToUInt32(written, 44));

            var reader = new MessageReader(written);

            Assert.IsTrue(GameMessageTurbineChatRequest.TryRead(ref reader, out var back));
            Assert.AreEqual(byId, back);

            var byName = byId with { RoomId = 0, RoomName = "General" };

            written = Write(byName);

            Assert.HasCount(36 + 12 + 15 + 11 + 4 + 12, written);
            Assert.AreEqual(1u, BitConverter.ToUInt32(written, 8));

            reader = new MessageReader(written);

            Assert.IsTrue(GameMessageTurbineChatRequest.TryRead(ref reader, out back));
            Assert.AreEqual(byName, back);
        }

        private static byte[] Write<T>(T message) where T : IMessageBody<T>
        {
            var writer = new MessageWriter(new byte[1024]);

            message.Write(ref writer);

            return writer.WrittenSpan.ToArray();
        }

        private static GameEventMagicUpdateEnchantment Read(byte[] fields)
        {
            var reader = new MessageReader(fields);

            Assert.IsTrue(GameEventMagicUpdateEnchantment.TryRead(ref reader, out var message));
            Assert.AreEqual(0, reader.Remaining);

            return message;
        }
    }
}
