using ACE.Entity.Enum;
using ACE.Networking.Common;
using ACE.Networking.Common.GameEvent;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventCloseTrade : GameEventMessage
    {
        public GameEventCloseTrade(Session session, EndTradeReason endTradeReason)
            : base(GameEventType.CloseTrade, GameMessageGroup.UIQueue, session, 8)
        {
            Writer.Write((uint)endTradeReason);
        }
    }
}
