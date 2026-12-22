using ACE.Entity.Enum;
using ACE.Server.WorldObjects;

namespace ACE.Server.Network.GameEvent.Events
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameEventTellBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                string messageText = "Text \u00FCx";
                Player player = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewPlayer(0x50002002u);
                ChatMessageType chatMessageType = (ChatMessageType)6;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(player.Session, GameEventType.Tell, Writer =>
                {
                    var name = worldObject.CreatureType == CreatureType.Olthoi ? worldObject.Name + "&" : worldObject.Name;
                    Writer.WriteString16L(messageText);
                    Writer.WriteString16L(name);
                    Writer.WriteGuid(worldObject.Guid);
                    Writer.WriteGuid(player.Guid);
                    Writer.Write((uint)chatMessageType);
                    Writer.Write(0u); // This is not documented in the xml's, but is found in the pcaps. The functionality seems the same with or without it.
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                string messageText = "Text \u00FCx";
                Player player = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewPlayer(0x50002002u);
                ChatMessageType chatMessageType = (ChatMessageType)6;
                return new GameEventTell(worldObject, messageText, player, chatMessageType);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }

        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore1_0()
        {
            byte[] Expected()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                string messageText = "Text \u00FCx";
                string senderName = "Text \u00FCxx";
                uint senderID = 0x80001003u;
                uint targetID = 0x80001004u;
                ChatMessageType chatMessageType = (ChatMessageType)8;
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Event(session, GameEventType.Tell, Writer =>
                {
                    Writer.WriteString16L(messageText);
                    Writer.WriteString16L(senderName);
                    Writer.Write(senderID);
                    Writer.Write(targetID);
                    Writer.Write((uint)chatMessageType);
                    Writer.Write(0u); // This is not documented in the xml's, but is found in the pcaps. The functionality seems the same with or without it.
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                Session session = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSession();
                string messageText = "Text \u00FCx";
                string senderName = "Text \u00FCxx";
                uint senderID = 0x80001003u;
                uint targetID = 0x80001004u;
                ChatMessageType chatMessageType = (ChatMessageType)8;
                return new GameEventTell(session, messageText, senderName, senderID, targetID, chatMessageType);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
