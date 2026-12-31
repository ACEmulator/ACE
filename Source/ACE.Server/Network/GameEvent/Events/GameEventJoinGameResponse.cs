using ACE.Entity;
using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventJoinGameResponse;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventJoinGameResponse : GameEventMessage
    {
        public GameEventJoinGameResponse(Session session, ObjectGuid boardGuid, ChessColor color)
            : base(GameEventType.JoinGameResponse, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(boardGuid.Full, color)))
        {
            // (int)color: -1 indicates failure, otherwise which team you are for this game
        }
    }
}
