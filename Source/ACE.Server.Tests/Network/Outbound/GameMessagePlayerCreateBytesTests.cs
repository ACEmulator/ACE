using ACE.Entity;

namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessagePlayerCreateBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                ObjectGuid guid = new ObjectGuid(0x50000000u);
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.PlayerCreate, Writer =>
                {
                    Writer.WriteGuid(guid);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                ObjectGuid guid = new ObjectGuid(0x50000000u);
                return new GameMessagePlayerCreate(guid);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
