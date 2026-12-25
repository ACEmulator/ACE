using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventQueryAgeResponse;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventQueryAgeResponse : GameEventMessage
    {
        public GameEventQueryAgeResponse(Session session, string targetName, string age)
            : base(GameEventType.QueryAgeResponse, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(targetName, age)))
        {
        }
    }
}
