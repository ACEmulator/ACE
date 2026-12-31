using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventFellowshipFellowUpdateDone;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventFellowshipFellowUpdateDone : GameEventMessage
    {
        // outdated message, not found in end of retail?
        public GameEventFellowshipFellowUpdateDone(Session session, WeenieError errorType = WeenieError.None)
            : base(GameEventType.FellowshipFellowUpdateDone, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition()))
        {
        }
    }
}
