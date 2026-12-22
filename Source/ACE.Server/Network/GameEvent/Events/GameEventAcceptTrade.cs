using ACE.Entity;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventAcceptTrade;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventAcceptTrade : GameEventMessage
    {
        public GameEventAcceptTrade(Session session, ObjectGuid whoAccepted)
            : base(GameEventType.AcceptTrade, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(whoAccepted.Full)))
        {
        }
    }
}
