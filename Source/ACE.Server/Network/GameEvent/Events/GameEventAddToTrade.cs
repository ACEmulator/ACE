using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventAddToTrade;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventAddToTrade : GameEventMessage
    {
        public GameEventAddToTrade(Session session, uint objectGuid, TradeSide tradeSide)
            : base(GameEventType.AddToTrade, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(objectGuid, tradeSide, 0u)))
        {
            // 0: location / slot
        }
    }
}
