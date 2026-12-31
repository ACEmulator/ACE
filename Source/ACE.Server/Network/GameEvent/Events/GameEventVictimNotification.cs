using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventVictimNotification;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventVictimNotification : GameEventMessage
    {
        public GameEventVictimNotification(Session session, string deathMessage)
            : base(GameEventType.VictimNotification, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(deathMessage)))
        {
            // sent to player when they die
        }
    }
}
