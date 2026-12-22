using ACE.Entity;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventResetTrade;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventResetTrade : GameEventMessage
    {
        public GameEventResetTrade(Session session, ObjectGuid whoReset)
            : base(GameEventType.ResetTrade, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(whoReset.Full)))
        {
        }
    }
}
