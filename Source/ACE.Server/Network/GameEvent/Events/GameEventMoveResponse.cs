using ACE.Entity;
using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventMoveResponse;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// Chess piece move response
    /// </summary>
    public class GameEventMoveResponse : GameEventMessage
    {
        public GameEventMoveResponse(Session session, ObjectGuid boardGuid, ChessMoveResult result)
            : base(GameEventType.MoveResponse, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(boardGuid.Full, result)))
        {
        }
    }
}
