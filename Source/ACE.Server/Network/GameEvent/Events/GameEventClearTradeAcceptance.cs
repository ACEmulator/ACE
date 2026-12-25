using ACE.Entity;
using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventClearTradeAcceptance;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventClearTradeAcceptance : GameEventMessage
    {
        public GameEventClearTradeAcceptance(Session session)
            : base(GameEventType.ClearTradeAcceptance, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition()))
        {
        }
    }
}
