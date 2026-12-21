using System;
using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Common.Messages;

namespace ACE.Networking.Tests.Messages
{
    [TestClass]
    public class MessageReaderWriterTests
    {
        [TestMethod]
        public void Numbers_AreLittleEndian_AndComeBack()
        {
            var writer = new MessageWriter(new byte[64]);

            writer.WriteByte(0x12);
            writer.WriteUInt16(0x3456);
            writer.WriteInt16(-2);
            writer.WriteUInt32(0x789ABCDE);
            writer.WriteInt32(-3);
            writer.WriteUInt64(0x0102030405060708);
            writer.WriteInt64(-4);
            writer.WriteSingle(1.5f);
            writer.WriteDouble(-2.25);
            writer.WriteVector3(new Vector3(1, 2, 3));

            Assert.AreEqual(53, writer.Length);

            CollectionAssert.AreEqual(new byte[] { 0x12, 0x56, 0x34, 0xFE, 0xFF, 0xDE, 0xBC, 0x9A, 0x78 }, writer.WrittenSpan.Slice(0, 9).ToArray());

            var reader = new MessageReader(writer.WrittenSpan);

            Assert.AreEqual((byte)0x12, reader.ReadByte());
            Assert.AreEqual((ushort)0x3456, reader.ReadUInt16());
            Assert.AreEqual((short)-2, reader.ReadInt16());
            Assert.AreEqual(0x789ABCDEu, reader.ReadUInt32());
            Assert.AreEqual(-3, reader.ReadInt32());
            Assert.AreEqual(0x0102030405060708ul, reader.ReadUInt64());
            Assert.AreEqual(-4L, reader.ReadInt64());
            Assert.AreEqual(1.5f, reader.ReadSingle());
            Assert.AreEqual(-2.25, reader.ReadDouble());
            Assert.AreEqual(new Vector3(1, 2, 3), reader.ReadVector3());

            Assert.AreEqual(0, reader.Remaining);
            Assert.IsFalse(reader.Failed);
        }

        [TestMethod]
        public void AReadPastTheEnd_FailsAndStaysFailed()
        {
            var reader = new MessageReader(new byte[] { 1, 0, 0, 0, 2, 0 });

            Assert.AreEqual(1u, reader.ReadUInt32());
            Assert.AreEqual(0u, reader.ReadUInt32());
            Assert.IsTrue(reader.Failed);

            // The two bytes that are there are not handed out after that
            Assert.AreEqual((ushort)0, reader.ReadUInt16());
            Assert.IsNull(reader.ReadString16());
            Assert.IsFalse(reader.TryReadUInt32(out _));

            var refused = new MessageReader(new byte[8]);

            refused.Fail();

            Assert.AreEqual(0u, refused.ReadUInt32());
            Assert.IsTrue(refused.Failed);
        }

        [TestMethod]
        [DataRow("", 4)]
        [DataRow("a", 4)]
        [DataRow("ab", 4)]
        [DataRow("abc", 8)]
        [DataRow("Asheron", 12)]
        public void String16_IsPaddedToFourBytes(string text, int size)
        {
            var writer = new MessageWriter(new byte[32]);

            writer.WriteString16(text);
            writer.WriteUInt32(0xAABBCCDD);

            Assert.AreEqual(size + 4, writer.Length);
            Assert.AreEqual(size, MessageWriter.GetString16Size(text));
            Assert.AreEqual((byte)text.Length, writer.WrittenSpan[0]);

            var reader = new MessageReader(writer.WrittenSpan);

            Assert.AreEqual(text, reader.ReadString16());
            Assert.AreEqual(0xAABBCCDDu, reader.ReadUInt32());
            Assert.IsFalse(reader.Failed);
        }

        [TestMethod]
        public void String16_UsesWindows1252()
        {
            var writer = new MessageWriter(new byte[64]);

            // The euro sign and the curly apostrophe are bytes 0x80 and 0x92 there
            writer.WriteString16("5\u20AC it\u2019s");

            CollectionAssert.AreEqual(new byte[] { 7, 0, (byte)'5', 0x80, (byte)' ', (byte)'i', (byte)'t', 0x92, (byte)'s', 0, 0, 0 }, writer.WrittenSpan.ToArray());

            var reader = new MessageReader(writer.WrittenSpan);

            Assert.AreEqual("5\u20AC it\u2019s", reader.ReadString16());

            // What the code page doesn't have becomes a question mark, each half of a pair of surrogates too, and the length counts the bytes
            writer = new MessageWriter(new byte[64]);
            writer.WriteString16("a\u4E2Db\U0001F600c");

            CollectionAssert.AreEqual(new byte[] { 6, 0, (byte)'a', (byte)'?', (byte)'b', (byte)'?', (byte)'?', (byte)'c' }, writer.WrittenSpan.ToArray());

            // Null is the empty text
            writer = new MessageWriter(new byte[64]);
            writer.WriteString16(null);

            CollectionAssert.AreEqual(new byte[] { 0, 0, 0, 0 }, writer.WrittenSpan.ToArray());
        }

        [TestMethod]
        public void String16_TakesATerminator_AndTheLongForm()
        {
            // retail: one terminator that was packed with the characters isn't part of the string
            var reader = new MessageReader(new byte[] { 3, 0, (byte)'h', (byte)'i', 0, 0, 0, 0 });

            Assert.AreEqual("hi", reader.ReadString16());
            Assert.AreEqual(0, reader.Remaining);

            // A text of 65,535 bytes or more: 0xFFFF, and the length in 32 bits
            var text = new string('x', 70000);
            var writer = new MessageWriter(new byte[16], growable: true);

            try
            {
                writer.WriteString16(text);

                Assert.AreEqual(MessageWriter.GetString16Size(text), writer.Length);
                Assert.AreEqual(70008, writer.Length);
                CollectionAssert.AreEqual(new byte[] { 0xFF, 0xFF, 0x70, 0x11, 0x01, 0x00, (byte)'x' }, writer.WrittenSpan.Slice(0, 7).ToArray());

                var back = new MessageReader(writer.WrittenSpan);

                Assert.AreEqual(text, back.ReadString16());
                Assert.AreEqual(0, back.Remaining);
            }
            finally
            {
                writer.Dispose();
            }

            // A length that the message doesn't have
            var cut = new MessageReader(new byte[] { 9, 0, (byte)'h', (byte)'i' });

            Assert.IsNull(cut.ReadString16());
            Assert.IsTrue(cut.Failed);
        }

        [TestMethod]
        public void Align_CountsFromTheStart()
        {
            var writer = new MessageWriter(new byte[32]);

            writer.Align();

            Assert.AreEqual(0, writer.Length);

            writer.WriteByte(1);
            writer.Align();

            Assert.AreEqual(4, writer.Length);

            writer.WriteUInt16(2);
            writer.WriteByte(3);
            writer.Align();
            writer.Align();

            CollectionAssert.AreEqual(new byte[] { 1, 0, 0, 0, 2, 0, 3, 0 }, writer.WrittenSpan.ToArray());

            // A text that starts off the multiple is padded to the multiple of the message, not of its own length
            writer.WriteByte(9);
            writer.WriteString16("a");

            Assert.AreEqual(12, writer.Length);

            var reader = new MessageReader(writer.WrittenSpan);

            reader.ReadByte();
            reader.Align();

            Assert.AreEqual(4, reader.Position);

            reader.Skip(5);

            Assert.AreEqual("a", reader.ReadString16());
            Assert.AreEqual(0, reader.Remaining);

            // A message may end without its padding
            var short1 = new MessageReader(new byte[] { 1, 0, (byte)'a' });

            Assert.AreEqual("a", short1.ReadString16());
            Assert.IsFalse(short1.Failed);
        }

        [TestMethod]
        public void WideString_ComesBack()
        {
            foreach (var text in new[] { "", "Hello", "\u4E2D\u6587", new string('w', 0x7F), new string('w', 0x80), new string('w', 0x3FFF) })
            {
                var writer = new MessageWriter(new byte[MessageWriter.GetWideStringSize(text)]);

                writer.WriteWideString(text);

                Assert.AreEqual(MessageWriter.GetWideStringSize(text), writer.Length);

                var reader = new MessageReader(writer.WrittenSpan);

                Assert.AreEqual(text, reader.ReadWideString());
                Assert.AreEqual(0, reader.Remaining);
            }

            Assert.ThrowsExactly<ArgumentException>(() =>
            {
                var writer = new MessageWriter(new byte[8]);

                writer.WriteWideString(new string('w', 0x4000));
            });
        }

        [TestMethod]
        public void CompressedNumbers_TakeOneTwoOrFourBytes()
        {
            var cases = new (uint Value, int Size)[] { (0, 1), (0x7F, 1), (0x80, 2), (0x3FFF, 2), (0x4000, 4), (0x123456, 4), (0x3FFFFFFF, 4) };

            foreach (var (value, size) in cases)
            {
                var writer = new MessageWriter(new byte[8]);

                writer.WriteCompressedUInt32(value);

                Assert.AreEqual(size, writer.Length, value.ToString("X"));

                var reader = new MessageReader(writer.WrittenSpan);

                Assert.AreEqual(value, reader.ReadCompressedUInt32());
                Assert.AreEqual(0, reader.Remaining);
            }

            Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            {
                var writer = new MessageWriter(new byte[8]);

                writer.WriteCompressedUInt32(0x40000000);
            });
        }

        [TestMethod]
        public void PackedIds_TakeTwoOrFourBytes()
        {
            var cases = new (uint Value, int Size)[] { (0, 2), (1, 2), (0x7FFF, 2), (0x8000, 4), (0x12345, 4), (0x7FFFFFFF, 4) };

            foreach (var (value, size) in cases)
            {
                var writer = new MessageWriter(new byte[8]);

                writer.WritePackedClassId(value);

                Assert.AreEqual(size, writer.Length, value.ToString("X"));

                var reader = new MessageReader(writer.WrittenSpan);

                Assert.AreEqual(value, reader.ReadPackedClassId());
                Assert.AreEqual(0, reader.Remaining);
            }

            // An icon, of the type that starts at 0x06000000: 2 bytes up to an offset of 0x3FFF, which is half of what a class id has
            foreach (var value in new uint[] { 0x06000001, 0x06001234, 0x06003FFF, 0x06004000, 0x06007FFF, 0x06008000, 0x0600FFFF, 0x06FFFFFF })
            {
                var writer = new MessageWriter(new byte[8]);

                writer.WritePackedDataId(value, 0x06000000);

                Assert.AreEqual(value - 0x06000000 <= 0x3FFF ? 2 : 4, writer.Length, value.ToString("X"));

                var reader = new MessageReader(writer.WrittenSpan);

                Assert.AreEqual(value, reader.ReadPackedDataId(0x06000000));
            }

            // As a retail server sent 0x060072E8, and as the client reads the 2 bytes that today's server sends for it
            var retail = new MessageWriter(new byte[8]);

            retail.WritePackedDataId(0x060072E8, 0x06000000);

            CollectionAssert.AreEqual(new byte[] { 0x00, 0x80, 0xE8, 0x72 }, retail.WrittenSpan.ToArray());

            var short2 = new MessageReader(new byte[] { 0xE8, 0x72 });

            Assert.AreEqual(0x060072E8u, short2.ReadPackedDataId(0x06000000));

            // No file is sent as an offset of zero, and comes back as zero. The type's first id, which is no file either, is sent the same.
            foreach (var value in new uint[] { 0, 0x06000000 })
            {
                var none = new MessageWriter(new byte[8]);

                none.WritePackedDataId(value, 0x06000000);

                CollectionAssert.AreEqual(new byte[] { 0, 0 }, none.WrittenSpan.ToArray());

                var reader = new MessageReader(none.WrittenSpan);

                Assert.AreEqual(0u, reader.ReadPackedDataId(0x06000000));
            }

            // An id that is not of the type is sent as the offset that it is
            var other = new MessageWriter(new byte[8]);

            other.WritePackedDataId(0x1234, 0x06000000);

            CollectionAssert.AreEqual(new byte[] { 0x34, 0x12 }, other.WrittenSpan.ToArray());
        }

        [TestMethod]
        public void Counts_ThatTheMessageCannotHold_AreRefused()
        {
            // Three entries of 8 bytes are claimed, and 16 bytes follow
            var message = new byte[20];

            message[0] = 3;

            var reader = new MessageReader(message);

            Assert.AreEqual(0, reader.ReadCount(8));
            Assert.IsTrue(reader.Failed);

            message[0] = 2;
            reader = new MessageReader(message);

            Assert.AreEqual(2, reader.ReadCount(8));
            Assert.IsFalse(reader.Failed);

            // A hash table's header: the count in the low 16 bits, the sender's bucket count above
            reader = new MessageReader(new byte[] { 1, 0, 0x40, 0, 9, 9, 9, 9 });

            Assert.AreEqual(1, reader.ReadTableCount(4));

            // A count that would be four thousand million entries
            reader = new MessageReader(new byte[] { 0xFF, 0xFF, 0xFF, 0xFF, 1, 2, 3, 4 });

            Assert.AreEqual(0, reader.ReadCount(1));
            Assert.IsTrue(reader.Failed);
        }

        [TestMethod]
        public void AFixedBuffer_RefusesWhatDoesNotFit()
        {
            Assert.ThrowsExactly<InvalidOperationException>(() =>
            {
                var writer = new MessageWriter(new byte[6]);

                writer.WriteUInt32(1);
                writer.WriteUInt32(2);
            });
        }

        [TestMethod]
        public void AGrowableWriter_MovesToThePool_AndAllocatesNothing()
        {
            Span<byte> start = stackalloc byte[16];

            // The pool's arrays are made on the first rounds
            for (var round = 0; round < 3; round++)
                WriteLongMessage(start);

            var before = GC.GetAllocatedBytesForCurrentThread();

            for (var round = 0; round < 100; round++)
                WriteLongMessage(start);

            Assert.AreEqual(0, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        private static void WriteLongMessage(Span<byte> start)
        {
            var writer = new MessageWriter(start, growable: true);

            try
            {
                for (var i = 0; i < 3000; i++)
                    writer.WriteUInt32((uint)i);

                writer.WriteString16("The quick brown fox");
                writer.WriteUInt32At(4, 0xFEEDFACE);

                Assert.AreEqual(12024, writer.Length);

                var reader = new MessageReader(writer.WrittenSpan);

                Assert.AreEqual(0u, reader.ReadUInt32());
                Assert.AreEqual(0xFEEDFACEu, reader.ReadUInt32());

                reader.Skip(2998 * 4);

                Assert.IsTrue(reader.ReadSpan(2).SequenceEqual(new byte[] { 19, 0 }));
            }
            finally
            {
                writer.Dispose();
            }
        }
    }
}
