using ACE.Entity;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventDeclineTrade;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventDeclineTrade : GameEventMessage
    {
        public GameEventDeclineTrade(Session session, ObjectGuid whoDeclined)
            : base(GameEventType.DeclineTrade, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(whoDeclined.Full)))
        {
        }
    }
}
