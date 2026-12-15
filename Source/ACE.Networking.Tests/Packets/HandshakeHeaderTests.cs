using System;
using System.Text;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Networking.Common.Packets;

namespace ACE.Networking.Tests.Packets
{
    [TestClass]
    public class HandshakeHeaderTests
    {
        [TestMethod]
        public void LoginRequest_IsReadAsWritten()
        {
            var random = new Random(1802);
            var buffer = new byte[WireFormat.MaxPayloadSize];

            for (var round = 0; round < 2000; round++)
            {
                // Every length of the padding, and passwords on both sides of the two-byte length
                var account = Text(random, round < 50 ? round : random.Next(1, 40));
                var password = Text(random, round % 4 == 0 ? random.Next(120, 140) : random.Next(0, 40));
                var timestamp = (uint)random.Next();

                var length = LoginRequestHeader.Write(buffer, "1802"u8, account, password, timestamp);

                Assert.IsTrue(LoginRequestHeader.TryParse(buffer.AsSpan(0, length), out var header), $"Round {round}");

                Assert.IsTrue(header.ClientVersion.SequenceEqual("1802"u8));
                Assert.AreEqual(NetAuthType.AccountPassword, header.AuthType);
                Assert.AreEqual(0u, header.AuthFlags);
                Assert.AreEqual(timestamp, header.Timestamp);
                Assert.IsTrue(header.Account.SequenceEqual(account), $"Round {round}");
                Assert.AreEqual(0, header.AccountToLoginAs.Length);
                Assert.IsTrue(header.Secret.SequenceEqual(password), $"Round {round}");

                // Cut short, or with a byte too many, it is not read
                Assert.IsFalse(LoginRequestHeader.TryParse(buffer.AsSpan(0, length - 1), out _), $"Round {round}");
                Assert.IsFalse(LoginRequestHeader.TryParse(buffer.AsSpan(0, length + 1), out _), $"Round {round}");
            }
        }

        /// <summary>
        /// The bytes for the account "testaccount" and the password "testpassword" at the timestamp 0x12345678, worked out by hand from the layout.
        /// </summary>
        [TestMethod]
        public void LoginRequest_HasItsLayout()
        {
            const string expected =
                "040031383032000031000000" +            // "1802", and 49 bytes behind this
                "020000000000000078563412" +            // account and password, no flags, the timestamp
                "0b00746573746163636f756e74000000" +    // "testaccount", padded
                "00000000" +                            // nobody to log in as
                "0d0000000c7465737470617373776f7264";   // 13 bytes: the length 12, "testpassword"

            var buffer = new byte[WireFormat.MaxPayloadSize];
            var length = LoginRequestHeader.Write(buffer, "1802"u8, "testaccount"u8, "testpassword"u8, 0x12345678);

            Assert.AreEqual(expected, Convert.ToHexStringLower(buffer.AsSpan(0, length)));
        }

        [TestMethod]
        public void LoginRequest_ThatDoesNotFit_IsRefused()
        {
            var buffer = new byte[WireFormat.MaxPayloadSize];

            Assert.ThrowsExactly<ArgumentException>(() => LoginRequestHeader.Write(buffer, "1802"u8, new byte[300], new byte[300], 0));
            Assert.ThrowsExactly<ArgumentException>(() => LoginRequestHeader.Write(new byte[40], "1802"u8, "testaccount"u8, "testpassword"u8, 0));
        }

        /// <summary>
        /// Bytes of any kind are read or refused, and never fault. What is read lies inside them.
        /// </summary>
        [TestMethod]
        public void LoginRequest_Damaged_IsReadOrRefused()
        {
            var random = new Random(77);
            var buffer = new byte[WireFormat.MaxPayloadSize];
            var read = 0;

            for (var round = 0; round < 200000; round++)
            {
                var length = LoginRequestHeader.Write(buffer, "1802"u8, Text(random, random.Next(1, 30)), Text(random, random.Next(0, 200)), 1);

                for (var changes = random.Next(1, 4); changes > 0; changes--)
                    buffer[random.Next(length)] = (byte)random.Next(256);

                if (random.Next(4) == 0)
                    length = random.Next(length + 1);

                if (!LoginRequestHeader.TryParse(buffer.AsSpan(0, length), out var header))
                    continue;

                read++;

                Assert.IsLessThanOrEqualTo(length, header.ClientVersion.Length + header.Account.Length + header.AccountToLoginAs.Length + header.Secret.Length);
            }

            Assert.IsGreaterThan(1000, read);
        }

        [TestMethod]
        public void ConnectRequest_IsReadAsWritten()
        {
            var header = new ConnectRequestHeader
            {
                ServerTime = 536068986.69,
                Cookie = 0x1122334455667788,
                NetId = 0x51,
                ServerSeed = 0xA1B2C3D4,
                ClientSeed = 0x0F1E2D3C,
                Unknown = 7
            };

            Span<byte> bytes = stackalloc byte[WireFormat.ConnectRequestSize];

            header.Write(bytes);

            Assert.AreEqual(Convert.ToHexStringLower(BitConverter.GetBytes(536068986.69)) + "8877665544332211" + "51000000" + "d4c3b2a1" + "3c2d1e0f" + "07000000", Convert.ToHexStringLower(bytes));

            var read = ConnectRequestHeader.Read(bytes);

            Assert.AreEqual(header.ServerTime, read.ServerTime);
            Assert.AreEqual(header.Cookie, read.Cookie);
            Assert.AreEqual(header.NetId, read.NetId);
            Assert.AreEqual(header.ServerSeed, read.ServerSeed);
            Assert.AreEqual(header.ClientSeed, read.ClientSeed);
            Assert.AreEqual(header.Unknown, read.Unknown);
        }

        private static byte[] Text(Random random, int length)
        {
            var text = new StringBuilder();

            for (var i = 0; i < length; i++)
                text.Append((char)random.Next('a', 'z' + 1));

            return Encoding.ASCII.GetBytes(text.ToString());
        }
    }
}
