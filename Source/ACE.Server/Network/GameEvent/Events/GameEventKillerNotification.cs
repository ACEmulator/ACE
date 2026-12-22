using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventKillerNotification;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventKillerNotification : GameEventMessage
    {
        public GameEventKillerNotification(Session session, string deathMessage)
            : base(GameEventType.KillerNotification, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(deathMessage)))
        {
            // sent to player when they kill something
        }
    }
}
