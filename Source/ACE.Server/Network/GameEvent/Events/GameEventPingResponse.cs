using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventPingResponse;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventPingResponse : GameEventMessage
    {
        public GameEventPingResponse(Session session)
            : base(GameEventType.PingResponse, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition()))
        {
        }
    }
}
