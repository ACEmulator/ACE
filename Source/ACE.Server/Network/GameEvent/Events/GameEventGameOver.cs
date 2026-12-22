using ACE.Entity;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventGameOver;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// End of chess game
    /// </summary>
    public class GameEventGameOver : GameEventMessage
    {
        public GameEventGameOver(Session session, ObjectGuid boardGuid, int teamWinner)
            : base(GameEventType.GameOver, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(boardGuid.Full, teamWinner)))
        {
        }
    }
}
