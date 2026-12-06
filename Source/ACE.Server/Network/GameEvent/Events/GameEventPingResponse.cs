using ACE.Networking.Common;
using ACE.Networking.Common.GameEvent;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventPingResponse : GameEventMessage
    {
        public GameEventPingResponse(Session session)
            : base(GameEventType.PingResponse, GameMessageGroup.UIQueue, session, 4) { }
    }
}
