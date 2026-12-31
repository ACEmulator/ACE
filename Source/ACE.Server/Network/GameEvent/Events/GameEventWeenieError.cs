using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventWeenieError;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventWeenieError : GameEventMessage
    {
        public GameEventWeenieError(Session session, WeenieError errorType)
            : base(GameEventType.WeenieError, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(errorType)))
        {
        }
    }
}
