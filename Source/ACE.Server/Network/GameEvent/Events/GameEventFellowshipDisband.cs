using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventFellowshipDisband;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventFellowshipDisband : GameEventMessage
    {
        public GameEventFellowshipDisband(Session session)
            : base(GameEventType.FellowshipDisband, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition()))
        {
            // empty base
        }
    }
}
