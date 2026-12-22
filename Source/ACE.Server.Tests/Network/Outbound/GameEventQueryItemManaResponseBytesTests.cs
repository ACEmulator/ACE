
namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventQueryItemManaResponseBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint target = 0x80001001u;
                float mana = 1.5f + 2;
                uint success = 1u;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.QueryItemManaResponse, Writer =>
                {
                    Writer.Write(target);
                    Writer.Write(mana);
                    Writer.Write(success);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint target = 0x80001001u;
                float mana = 1.5f + 2;
                uint success = 1u;
                return new GameEventQueryItemManaResponse(session, target, mana, success);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }

        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_1()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint target = 0x80001001u;
                float mana = 1.5f + 2;
                uint success = 0u;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.QueryItemManaResponse, Writer =>
                {
                    Writer.Write(target);
                    Writer.Write(mana);
                    Writer.Write(success);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint target = 0x80001001u;
                float mana = 1.5f + 2;
                uint success = 0u;
                return new GameEventQueryItemManaResponse(session, target, mana, success);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
