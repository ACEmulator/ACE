using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventCommunicationTransientString;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventCommunicationTransientString : GameEventMessage
    {
        public GameEventCommunicationTransientString(Session session, string message)
            : base(GameEventType.CommunicationTransientString, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(message)))
        {
        }
    }
}
