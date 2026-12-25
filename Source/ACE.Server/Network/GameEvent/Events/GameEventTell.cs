using ACE.Entity.Enum;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventTell;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventTell : GameEventMessage
    {
        public GameEventTell(WorldObject worldObject, string messageText, Player player, ChatMessageType chatMessageType)
            : base(GameEventType.Tell, GameMessageGroup.UIQueue, player.Session, BuildEvent(player.Session, new Definition(
                messageText,
                worldObject.CreatureType == CreatureType.Olthoi ? worldObject.Name + "&" : worldObject.Name,
                worldObject.Guid.Full,
                player.Guid.Full,
                chatMessageType,
                0u)))
        {
            // 0u: This is not documented in the xml's, but is found in the pcaps. The functionality seems the same with or without it.
        }

        public GameEventTell(Session session, string messageText, string senderName, uint senderID, uint targetID, ChatMessageType chatMessageType)
            : base(GameEventType.Tell, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(
                messageText,
                senderName,
                senderID,
                targetID,
                chatMessageType,
                0u)))
        {
            // 0u: This is not documented in the xml's, but is found in the pcaps. The functionality seems the same with or without it.
        }
    }
}
