using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventChannelBroadcast;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventChannelBroadcast : GameEventMessage
    {
        public GameEventChannelBroadcast(Session session, Channel chatChannel, string senderName, string messageText)
            : base(GameEventType.ChannelBroadcast, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(chatChannel, senderName, messageText)))
        {
            // senderName: This should be "" when sending back to initiator which makes client go "You Say..." instead of "PlayerName says..."
        }
    }
}
