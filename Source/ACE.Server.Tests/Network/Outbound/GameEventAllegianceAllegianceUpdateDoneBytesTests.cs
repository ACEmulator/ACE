using ACE.Entity.Enum;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventAllegianceAllegianceUpdateDoneBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                WeenieError errorType = (WeenieError)4;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.AllegianceAllegianceUpdateDone, Writer =>
                {
                    Writer.Write((uint)errorType);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                WeenieError errorType = (WeenieError)4;
                return new GameEventAllegianceAllegianceUpdateDone(session, errorType);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
