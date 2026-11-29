using ACE.Entity.Enum;
using ACE.Networking.Common;
using ACE.Networking.Common.GameEvent;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventWeenieError : GameEventMessage
    {
        public GameEventWeenieError(Session session, WeenieError errorType)
            : base(GameEventType.WeenieError, GameMessageGroup.UIQueue, session, 8)
        {
            Writer.Write((uint)errorType);
        }
    }
}
