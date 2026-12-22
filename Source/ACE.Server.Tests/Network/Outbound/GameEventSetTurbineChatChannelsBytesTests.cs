using ACE.Server.Entity;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventSetTurbineChatChannelsBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint allegiance = 0x80001001u;
                uint society = 0x80001002u;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.SetTurbineChatChannels, Writer =>
                {
                    Writer.Write(allegiance);
                    Writer.Write(TurbineChatChannel.General);
                    Writer.Write(TurbineChatChannel.Trade);
                    Writer.Write(TurbineChatChannel.LFG);
                    Writer.Write(TurbineChatChannel.Roleplay);
                    Writer.Write(TurbineChatChannel.Olthoi);
                    Writer.Write(society);
                    Writer.Write(TurbineChatChannel.SocietyCelestialHand);
                    Writer.Write(TurbineChatChannel.SocietyEldrytchWeb);
                    Writer.Write(TurbineChatChannel.SocietyRadiantBlood);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint allegiance = 0x80001001u;
                uint society = 0x80001002u;
                return new GameEventSetTurbineChatChannels(session, allegiance, society);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
