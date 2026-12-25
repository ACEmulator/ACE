using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Common.Extensions;
using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Networking.Common.Messages;
using ACE.Networking.Common.Messages.GameMessages;
using ACE.Networking.Common.Messages.Structures;
using ACE.Server.Network.Structure;

using SetCharacterOptionsHandler = ACE.Server.Network.GameAction.Actions.GameActionSetCharacterOptions;
using SetCharacterOptionsMessage = ACE.Networking.Common.Messages.GameActions.GameActionSetCharacterOptions;

namespace ACE.Server.Tests.Network
{
    /// <summary>
    /// Character creation, the dat interrogation response, the character options and Turbine chat take the library's definitions.
    /// What the server makes of one is what its own readers made of the same bytes.
    /// </summary>
    [TestClass]
    public class InboundStructureTests
    {
        // The client's strings are one byte per character
        private static readonly Encoding clientEncoding = CodePagesEncodingProvider.Instance.GetEncoding(1252);

        [TestMethod]
        public void ACreatedCharacterIsTheOneReadFromTheBytes()
        {
            var random = new Random(1);

            for (var i = 0; i < 500; i++)
            {
                uint Next() => (uint)random.Next(1000);

                var skills = Enumerable.Range(0, i % 60).Select(_ => (SkillAdvancementClass)random.Next(4)).ToArray();

                var message = new GameMessageCharacterCreate("account" + new string('x', i % 5), new CharacterGenerationResult(
                    (HeritageGroup)random.Next(1, 14), Next(), new CharacterAppearance(Next(), Next(), Next(), Next(), Next(), Next(), uint.MaxValue, Next(), Next(), Next(), Next(), Next(), Next(), Next(),
                        random.NextDouble(), random.NextDouble(), random.NextDouble(), random.NextDouble(), random.NextDouble(), random.NextDouble()),
                    random.Next(-1, 10), Next(), Next(), Next(), Next(), Next(), Next(), Next(), Next(), skills, "Name \u00FC" + new string('y', i % 7), Next(), random.Next(2) == 0, random.Next(2) == 0));

                var bytes = Written(message);

                var before = new CharacterCreateInfo();
                var reader = new BinaryReader(new MemoryStream(bytes), clientEncoding);

                Assert.AreEqual(message.Account, reader.ReadString16L());
                before.Unpack(reader);

                var now = Read<GameMessageCharacterCreate>(bytes).Character.ToCharacterCreateInfo();

                SameProperties(before, now, nameof(CharacterCreateInfo.Appearance));
                SameProperties(before.Appearance, now.Appearance);
                CollectionAssert.AreEqual(before.SkillAdvancementClasses, now.SkillAdvancementClasses);
            }
        }

        [TestMethod]
        public void TheIterationsOfADatFileAreTheOnesReadFromTheBytes()
        {
            // All up to 982; three single ones; a gap; none
            var lists = new[]
            {
                DatIterationList.UpTo(0, 1, 982),
                new DatIterationList(1, 2, 3, new[] { 1, 5, 9 }),
                new DatIterationList(1, 3, 13, new[] { -10, 1, 20, 22, 23 }),
                DatIterationList.UpTo(0x69466948, 1, 0),
            };

            var bytes = Written(new GameMessageDDDInterrogationResponse(1, lists, Array.Empty<DatIterationList>(), 0));
            var read = Read<GameMessageDDDInterrogationResponse>(bytes).IterationsWithKeys;
            var reader = new BinaryReader(new MemoryStream(bytes));

            reader.ReadUInt32(); // the language

            Assert.AreEqual(reader.ReadInt32(), read.Count);

            foreach (var entry in read)
            {
                Assert.AreEqual(reader.ReadInt32(), entry.FileType);
                Assert.AreEqual(reader.ReadInt32(), entry.FileId);

                var iterations = reader.ReadInt32();
                var ints = new List<int>();

                for (var counted = 0; counted != iterations;)
                {
                    var number = reader.ReadInt32();

                    counted += number < 0 ? -number - 1 : 1;
                    ints.Add(number);
                }

                var set = new CMostlyConsecutiveIntSet(in entry);

                Assert.AreEqual(iterations, set.Iterations);
                CollectionAssert.AreEqual(ints, set.Ints);
            }
        }

        /// <summary>
        /// The server used to keep all that was left of the message. Characters keep the same bytes now, the padding included.
        /// </summary>
        [TestMethod]
        public void TheKeptGameplayOptionsAreTheRestOfTheMessage()
        {
            // 1 to 5 values of one byte (the visibility of a window) give every remainder
            for (var count = 1; count <= 5; count++)
            {
                var layout = new List<byte> { 1, 0, 0, 0, 0, (byte)count };

                for (var i = 0; i < count; i++)
                    layout.AddRange(new byte[] { 0x8A, 0, 0, 0x10, 0x8A, 0, 0, 0x10, 1 });

                var bytes = Written(new SetCharacterOptionsMessage(new PlayerOptions { Options1 = (CharacterOptions1)0x50C4A54A, Options2 = (CharacterOptions2)0x948700, GameplayOptions = layout.ToArray() }));
                var options = Read<SetCharacterOptionsMessage>(bytes).Options;
                var kept = SetCharacterOptionsHandler.PadGameplayOptions(options.GameplayOptions.Span);

                Assert.AreEqual(layout.Count, options.GameplayOptions.Length);
                Assert.AreEqual(0, kept.Length % 4);

                // the flags, the first options, one spell bar without spells and the second options come before it
                Assert.AreEqual(Convert.ToHexString(bytes.AsSpan(16)), Convert.ToHexString(kept));
            }
        }

        [TestMethod]
        public void ATurbineChatRequestIsTheOneReadFromTheBytes()
        {
            foreach (var length in new[] { 0, 1, 127, 128, 300 })
            {
                var text = new string('\u00FC', length);
                var bytes = Written(new GameMessageTurbineChatRequest { TargetType = 1, ContextId = 0x71, RoomId = 7, Text = text, SenderId = 0x50000001, ChatType = ChatType.Trade });
                var reader = new BinaryReader(new MemoryStream(bytes));

                reader.ReadUInt32();
                Assert.AreEqual((uint)ChatNetworkBlobType.NETBLOB_REQUEST_BINARY, reader.ReadUInt32());
                Assert.AreEqual((uint)ChatNetworkBlobDispatchType.ASYNCMETHOD_SENDTOROOMBYID, reader.ReadUInt32());
                reader.ReadBytes(24);

                var request = Read<GameMessageTurbineChatRequest>(bytes);

                Assert.AreEqual(reader.ReadUInt32(), request.ContextId);
                reader.ReadBytes(8);
                Assert.AreEqual(reader.ReadUInt32(), request.RoomId);

                int characters = reader.ReadByte();

                if ((characters & 0x80) > 0)
                    characters = ((characters & 0x7F) << 8) | reader.ReadByte();

                Assert.AreEqual(Encoding.Unicode.GetString(reader.ReadBytes(characters * 2)), request.Text);

                reader.ReadUInt32();
                Assert.AreEqual(reader.ReadUInt32(), request.SenderId);
                reader.ReadUInt32();
                Assert.AreEqual((ChatType)reader.ReadUInt32(), request.ChatType);
                Assert.IsNull(request.RoomName);
            }
        }

        private static byte[] Written<T>(in T message) where T : IMessageBody<T>
        {
            var writer = new MessageWriter(new byte[1024], growable: true);

            message.Write(ref writer);

            return writer.WrittenSpan.ToArray();
        }

        private static T Read<T>(byte[] bytes) where T : IMessageBody<T>
        {
            var reader = new MessageReader(bytes);

            Assert.IsTrue(T.TryRead(ref reader, out var message));

            return message;
        }

        private static void SameProperties(object before, object now, string except = null)
        {
            foreach (var property in before.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public).Where(p => p.Name != except))
                Assert.AreEqual(property.GetValue(before), property.GetValue(now), property.Name);
        }
    }
}
