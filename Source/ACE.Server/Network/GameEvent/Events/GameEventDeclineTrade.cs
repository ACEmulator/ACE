using ACE.Entity;
using ACE.Networking.Common;
using ACE.Networking.Common.GameEvent;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventDeclineTrade : GameEventMessage
    {
        public GameEventDeclineTrade(Session session, ObjectGuid whoDeclined)
            : base(GameEventType.DeclineTrade, GameMessageGroup.UIQueue, session, 8)
        {
            Writer.WriteGuid(whoDeclined);
        }
    }
}
