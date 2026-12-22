using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventFellowshipQuit;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventFellowshipQuit : GameEventMessage
    {
        public GameEventFellowshipQuit(Session session, uint playerId)
            : base(GameEventType.FellowshipQuit, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(playerId)))
        {
        }
    }
}
