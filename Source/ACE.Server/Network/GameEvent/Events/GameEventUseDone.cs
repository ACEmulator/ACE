using ACE.Entity.Enum;
using ACE.Networking.Common;
using ACE.Networking.Common.GameEvent;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventUseDone : GameEventMessage
    {
        public GameEventUseDone(Session session, WeenieError errorType = WeenieError.None)
            : base(GameEventType.UseDone, GameMessageGroup.UIQueue, session, 8)
        {
            Writer.Write((uint)errorType);
        }
    }
}
