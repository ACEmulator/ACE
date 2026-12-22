using ACE.Entity.Enum;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventWieldItemBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint objectId = 0x80001001u;
                EquipMask newLocation = (EquipMask)5;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.WieldObject, Writer =>
                {
                    Writer.Write(objectId);
                    Writer.Write((int)newLocation);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint objectId = 0x80001001u;
                EquipMask newLocation = (EquipMask)5;
                return new GameEventWieldItem(session, objectId, newLocation);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
