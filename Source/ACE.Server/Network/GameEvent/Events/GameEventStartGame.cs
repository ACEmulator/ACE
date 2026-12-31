using ACE.Entity;
using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventStartGame;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// Starts a chess game
    /// </summary>
    public class GameEventStartGame: GameEventMessage
    {
        public GameEventStartGame(Session session, ObjectGuid boardGuid, ChessColor color)
            : base(GameEventType.StartGame, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(boardGuid.Full, color)))
        {
            // (int)color: which team that should go first
        }
    }
}
