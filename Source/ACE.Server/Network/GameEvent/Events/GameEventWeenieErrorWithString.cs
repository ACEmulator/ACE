using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventWeenieErrorWithString;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventWeenieErrorWithString : GameEventMessage
    {
        public GameEventWeenieErrorWithString(Session session, WeenieErrorWithString errorType, string message)
            : base(GameEventType.WeenieErrorWithString, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(errorType, message)))
        {
        }
    }
}
