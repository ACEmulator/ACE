using ACE.Entity;

namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessagePlayerKilledBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                string deathMessage = "Text \u00FC";
                ObjectGuid victimId = new ObjectGuid(0x50000001u);
                ObjectGuid killerId = new ObjectGuid(0x50000002u);
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.PlayerKilled, Writer =>
                {
                    // player broadcasts when they die, including to self
                    Writer.WriteString16L(deathMessage);
                    Writer.WriteGuid(victimId);
                    Writer.WriteGuid(killerId);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                string deathMessage = "Text \u00FC";
                ObjectGuid victimId = new ObjectGuid(0x50000001u);
                ObjectGuid killerId = new ObjectGuid(0x50000002u);
                return new GameMessagePlayerKilled(deathMessage, victimId, killerId);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
