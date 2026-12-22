using ACE.Entity.Enum;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventWeenieErrorWithStringBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                WeenieErrorWithString errorType = (WeenieErrorWithString)4;
                string message = "Text \u00FCxx";
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.WeenieErrorWithString, Writer =>
                {
                    Writer.Write((uint)errorType);
                    Writer.WriteString16L(message);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                WeenieErrorWithString errorType = (WeenieErrorWithString)4;
                string message = "Text \u00FCxx";
                return new GameEventWeenieErrorWithString(session, errorType, message);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
