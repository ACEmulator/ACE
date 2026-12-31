using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventUpdateHealth;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventUpdateHealth : GameEventMessage
    {
        public GameEventUpdateHealth(Session session, uint objectid, float health)
            : base(GameEventType.UpdateHealth, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(objectid, health)))
        {
        }
    }
}
