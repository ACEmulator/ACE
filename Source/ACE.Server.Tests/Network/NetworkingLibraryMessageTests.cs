using System;
using System.Text;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Networking.Common.Messages;
using ACE.Networking.Common.Messages.Structures;
using ACE.Server.Network.GameMessages;

using LibraryMessages = ACE.Networking.Common.Messages.GameMessages;
using LibraryResponse = ACE.Networking.Common.Messages.CharacterGenerationVerificationResponse;
using ServerMessages = ACE.Server.Network.GameMessages.Messages;
using ServerResponse = ACE.Server.Network.Enum.CharacterGenerationVerificationResponse;

namespace ACE.Server.Tests.Network
{
    /// <summary>
    /// The message definitions of ACE.Networking beside the server's own message classes, before the server moves over to them.<para />
    /// Only the classes that can be made without a session, a player or a world object are here: for those a message is the same bytes from both,
    /// and it goes out in the same queue.
    /// </summary>
    [TestClass]
    public class NetworkingLibraryMessageTests
    {
        private const string Text = "Seven words of text, with an umlaut: \u00FC";

        [ClassInitialize]
        public static void RegisterTheCodePage(TestContext context)
        {
            // The server's writer asks for code page 1252 by its number, which works once this is done: the server does it when it starts
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        [TestMethod]
        public void TheLibraryWritesTextMessagesAsTheServerDoes()
        {
            Same(new ServerMessages.GameMessageSystemChat(Text, ChatMessageType.Broadcast), new LibraryMessages.GameMessageServerMessage(Text, ChatMessageType.Broadcast));
            Same(new ServerMessages.GameMessageSystemChat(string.Empty, ChatMessageType.Emote), new LibraryMessages.GameMessageServerMessage(string.Empty, ChatMessageType.Emote));

            Same(new ServerMessages.GameMessageHearSpeech(Text, "Ann", 0x50000001, ChatMessageType.Speech), new LibraryMessages.GameMessageHearSpeech(Text, "Ann", 0x50000001, ChatMessageType.Speech));

            Same(
                new ServerMessages.GameMessageHearRangedSpeech(Text, "Ann", 0x50000001, 25.5f, ChatMessageType.Emote),
                new LibraryMessages.GameMessageHearRangedSpeech(Text, "Ann", 0x50000001, 25.5f, ChatMessageType.Emote));

            Same(new ServerMessages.GameMessageEmoteText(0x50000001, "Ann", Text), new LibraryMessages.GameMessageEmoteText(0x50000001, "Ann", Text));
            Same(new ServerMessages.GameMessageSoulEmote(0x50000001, "Ann", Text), new LibraryMessages.GameMessageSoulEmote(0x50000001, "Ann", Text));
        }

        [TestMethod]
        public void TheLibraryWritesLoginMessagesAsTheServerDoes()
        {
            Same(new ServerMessages.GameMessageServerName("A world", 12, 300), new LibraryMessages.GameMessageServerName(12, 300, "A world"));
            Same(new ServerMessages.GameMessageServerName("A world"), new LibraryMessages.GameMessageServerName(0, -1, "A world"));

            Same(
                new ServerMessages.GameMessageCharacterError(ACE.Server.Network.Enum.CharacterError.Logon),
                new LibraryMessages.GameMessageCharacterError(ACE.Networking.Common.Messages.CharacterError.Logon));

            Same(new ServerMessages.GameMessageCharacterDelete(), new LibraryMessages.GameMessageCharacterDelete());
            Same(new ServerMessages.GameMessageCharacterLogOff(), new LibraryMessages.GameMessageCharacterLogOff());
            Same(new ServerMessages.GameMessageCharacterEnterWorldServerReady(), new LibraryMessages.GameMessageCharacterEnterWorldServerReady());

            Same(new ServerMessages.GameMessageBootAccount(" because of this"), new LibraryMessages.GameMessageAccountBoot(" because of this"));
            Same(new ServerMessages.GameMessageBootAccount(), new LibraryMessages.GameMessageAccountBoot(null));

            var character = new CharacterIdentity(0x50000001, "Ann", 0);

            Same(
                new ServerMessages.GameMessageCharacterCreateResponse(ServerResponse.Ok, new ObjectGuid(0x50000001), "Ann"),
                new LibraryMessages.GameMessageCharacterCreateResponse(LibraryResponse.Ok, character));

            Same(
                new ServerMessages.GameMessageCharacterCreateResponse(ServerResponse.NameInUse, new ObjectGuid(0x50000001), "Ann"),
                new LibraryMessages.GameMessageCharacterCreateResponse(LibraryResponse.NameInUse, null));

            // The answer to a restored character is the answer to a new one
            Same(
                new ServerMessages.GameMessageCharacterRestore(0x50000001, "Ann", 3600),
                new LibraryMessages.GameMessageCharacterCreateResponse(LibraryResponse.Ok, character with { SecondsGreyedOut = 3600 }));
        }

        [TestMethod]
        public void TheLibraryWritesDatAndEffectMessagesAsTheServerDoes()
        {
            Same(new ServerMessages.GameMessageDDDErrorMessage(6, 0x06001234, 2), new LibraryMessages.GameMessageDDDErrorMessage(6, 0x06001234, 2));
            Same(new ServerMessages.GameMessageDDDEndDDD(), new LibraryMessages.GameMessageDDDEndDDD());

            Same(new ServerMessages.GameMessageSound(new ObjectGuid(0x50000001), Sound.Speak1, 0.5f), new LibraryMessages.GameMessageSound(0x50000001, Sound.Speak1, 0.5f));
            Same(new ServerMessages.GameMessageScript(new ObjectGuid(0x50000001), PlayScript.Test2, 1.5f), new LibraryMessages.GameMessagePlayEffect(0x50000001, PlayScript.Test2, 1.5f));
        }

        private static void Same<T>(GameMessage server, T library) where T : IGameMessage<T>
        {
            var writer = new MessageWriter(new byte[64], growable: true);

            try
            {
                MessageHeader.Write(ref writer, T.Opcode);
                library.Write(ref writer);

                Assert.AreEqual(Convert.ToHexString(server.Data.ToArray()), Convert.ToHexString(writer.WrittenSpan), typeof(T).Name);
            }
            finally
            {
                writer.Dispose();
            }

            Assert.AreEqual((uint)server.Opcode, (uint)T.Opcode, typeof(T).Name);
            Assert.AreEqual((uint)server.Group, (uint)T.Queue, typeof(T).Name);
        }
    }
}
