using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventEvasionDefenderNotification;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventEvasionDefenderNotification : GameEventMessage
    {
        public GameEventEvasionDefenderNotification(Session session, string attackerName)
            : base(GameEventType.EvasionDefenderNotification, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(attackerName)))
        {
        }
    }
}
