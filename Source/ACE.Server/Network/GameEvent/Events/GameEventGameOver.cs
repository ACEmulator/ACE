using ACE.Entity;
using ACE.Networking.Common;
using ACE.Networking.Common.GameEvent;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// End of chess game
    /// </summary>
    public class GameEventGameOver : GameEventMessage
    {
        public GameEventGameOver(Session session, ObjectGuid boardGuid, int teamWinner)
            : base(GameEventType.GameOver, GameMessageGroup.UIQueue, session, 8)
        {
            Writer.Write(boardGuid.Full);
            Writer.Write(teamWinner);
        }
    }
}
