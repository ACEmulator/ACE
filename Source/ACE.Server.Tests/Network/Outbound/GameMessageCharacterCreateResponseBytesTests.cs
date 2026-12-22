using ACE.Entity;
using ACE.Server.Network.Enum;

namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessageCharacterCreateResponseBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                CharacterGenerationVerificationResponse response = CharacterGenerationVerificationResponse.Ok;
                ObjectGuid guid = new ObjectGuid(0x50000001u);
                string charName = "Text \u00FCxx";
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.CharacterCreateResponse, Writer =>
                {
                    Writer.Write((uint)response);
                    if (response == CharacterGenerationVerificationResponse.Ok)
                    {
                    Writer.WriteGuid(guid);
                    Writer.WriteString16L(charName);
                    Writer.Write(0u);
                    }
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                CharacterGenerationVerificationResponse response = CharacterGenerationVerificationResponse.Ok;
                ObjectGuid guid = new ObjectGuid(0x50000001u);
                string charName = "Text \u00FCxx";
                return new GameMessageCharacterCreateResponse(response, guid, charName);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }

        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_1()
        {
            byte[] Expected()
            {
                CharacterGenerationVerificationResponse response = (CharacterGenerationVerificationResponse)3;
                ObjectGuid guid = new ObjectGuid(0x50000001u);
                string charName = "Text \u00FCxx";
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.CharacterCreateResponse, Writer =>
                {
                    Writer.Write((uint)response);
                    if (response == CharacterGenerationVerificationResponse.Ok)
                    {
                    Writer.WriteGuid(guid);
                    Writer.WriteString16L(charName);
                    Writer.Write(0u);
                    }
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                CharacterGenerationVerificationResponse response = (CharacterGenerationVerificationResponse)3;
                ObjectGuid guid = new ObjectGuid(0x50000001u);
                string charName = "Text \u00FCxx";
                return new GameMessageCharacterCreateResponse(response, guid, charName);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
