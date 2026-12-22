using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventAttackDone;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventAttackDone : GameEventMessage
    {
        public GameEventAttackDone(Session session, WeenieError errorType = WeenieError.None)
            : base(GameEventType.AttackDone, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(errorType)))
        {
        }
    }
}
