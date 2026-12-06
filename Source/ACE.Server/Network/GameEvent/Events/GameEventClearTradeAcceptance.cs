using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Networking.Common;
using ACE.Networking.Common.GameEvent;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventClearTradeAcceptance : GameEventMessage
    {
        public GameEventClearTradeAcceptance(Session session)
            : base(GameEventType.ClearTradeAcceptance, GameMessageGroup.UIQueue, session, 4)
        {
        }
    }
}
