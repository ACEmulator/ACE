using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventUseDone;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventUseDone : GameEventMessage
    {
        public GameEventUseDone(Session session, WeenieError errorType = WeenieError.None)
            : base(GameEventType.UseDone, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(errorType)))
        {
        }
    }
}
