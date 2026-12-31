using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventEvasionAttackerNotification;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventEvasionAttackerNotification : GameEventMessage
    {
        public GameEventEvasionAttackerNotification(Session session, string defenderName)
            : base(GameEventType.EvasionAttackerNotification, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(defenderName)))
        {
        }
    }
}
