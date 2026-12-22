
namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventUpdateHealthBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint objectid = 0x80001001u;
                float health = 1.5f + 2;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.UpdateHealth, Writer =>
                {
                    Writer.Write(objectid);
                    Writer.Write(health);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint objectid = 0x80001001u;
                float health = 1.5f + 2;
                return new GameEventUpdateHealth(session, objectid, health);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
