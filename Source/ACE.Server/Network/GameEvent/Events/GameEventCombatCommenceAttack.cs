using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventCombatCommenceAttack;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventCombatCommenceAttack : GameEventMessage
    {
        public GameEventCombatCommenceAttack(Session session)
            : base(GameEventType.CombatCommenceAttack, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition()))
        {
        }
    }
}
