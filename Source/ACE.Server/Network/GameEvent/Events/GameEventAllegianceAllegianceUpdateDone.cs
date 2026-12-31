using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventAllegianceAllegianceUpdateDone;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventAllegianceAllegianceUpdateDone : GameEventMessage
    {
        public GameEventAllegianceAllegianceUpdateDone(Session session, WeenieError errorType = WeenieError.None)
            : base(GameEventType.AllegianceAllegianceUpdateDone, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(errorType)))
        {
        }
    }
}
