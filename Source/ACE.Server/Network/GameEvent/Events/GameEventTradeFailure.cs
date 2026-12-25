using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventTradeFailure;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventTradeFailure : GameEventMessage
    {
        public GameEventTradeFailure(Session session, uint objectGuid, WeenieError reason)
            : base(GameEventType.TradeFailure, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(objectGuid, reason)))
        {
        }
    }
}
