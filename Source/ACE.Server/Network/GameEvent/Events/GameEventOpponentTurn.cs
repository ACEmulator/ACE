using ACE.Entity;
using ACE.Server.Network.Structure;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventOpponentTurn;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// Chess opponent turn
    /// </summary>
    public class GameEventOpponentTurn : GameEventMessage
    {
        public GameEventOpponentTurn(Session session, ObjectGuid boardGuid, ChessMoveData moveData)
            : base(GameEventType.OpponentTurn, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(boardGuid.Full, moveData.Color, moveData.ToDefinition())))
        {
        }
    }
}
