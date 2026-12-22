
namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventMagicRemoveSpellBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                ushort spellId = (ushort)(0x8001 + 1);
                ushort layer = (ushort)(0x8001 + 2);
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.MagicRemoveSpell, Writer =>
                {
                    Writer.Write(spellId);
                    Writer.Write(layer);    // unused?
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                ushort spellId = (ushort)(0x8001 + 1);
                ushort layer = (ushort)(0x8001 + 2);
                return new GameEventMagicRemoveSpell(session, spellId, layer);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
