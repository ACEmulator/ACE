
namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessageDDDErrorMessageBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                uint resourceType = 0x80001000u;
                uint dataId = 0x80001001u;
                uint errorType = 0x80001002u;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.DDD_ErrorMessage, Writer =>
                {
                    Writer.Write(resourceType);
                    Writer.Write(dataId);
                    Writer.Write(errorType);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                uint resourceType = 0x80001000u;
                uint dataId = 0x80001001u;
                uint errorType = 0x80001002u;
                return new GameMessageDDDErrorMessage(resourceType, dataId, errorType);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
