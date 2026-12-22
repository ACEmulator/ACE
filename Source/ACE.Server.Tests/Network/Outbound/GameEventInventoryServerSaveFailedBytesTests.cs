using ACE.Entity.Enum;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventInventoryServerSaveFailedBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint itemGuid = 0x80001001u;
                WeenieError errorType = (WeenieError)5;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.InventoryServerSaveFailed, Writer =>
                {
                    Writer.Write(itemGuid);
                    // client doesn't show this error mostly, and defaults to specific error messages,
                    // depending on the item name + action
                    // there are some exceptions, such as WeenieError.ActionCancelled being appended
                    Writer.Write((uint)errorType);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                uint itemGuid = 0x80001001u;
                WeenieError errorType = (WeenieError)5;
                return new GameEventInventoryServerSaveFailed(session, itemGuid, errorType);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
