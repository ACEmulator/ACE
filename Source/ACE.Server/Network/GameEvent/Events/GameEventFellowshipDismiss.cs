using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventFellowshipDismiss;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventFellowshipDismiss : GameEventMessage
    {
        public GameEventFellowshipDismiss(Session session, Player dismissedPlayer)
            : base(GameEventType.FellowshipDismiss, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(dismissedPlayer.Guid.Full)))
        {
            // can be both S2C and C2S?
        }
    }
}
