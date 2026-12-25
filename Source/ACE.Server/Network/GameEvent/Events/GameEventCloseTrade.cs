using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventCloseTrade;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventCloseTrade : GameEventMessage
    {
        public GameEventCloseTrade(Session session, EndTradeReason endTradeReason)
            : base(GameEventType.CloseTrade, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(endTradeReason)))
        {
        }
    }
}
