using ACE.Server.Network.Enum;

namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessageCharacterErrorBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                CharacterError error = (CharacterError)3;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.CharacterError, Writer =>
                {
                    Writer.Write((uint)error);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                CharacterError error = (CharacterError)3;
                return new GameMessageCharacterError(error);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
