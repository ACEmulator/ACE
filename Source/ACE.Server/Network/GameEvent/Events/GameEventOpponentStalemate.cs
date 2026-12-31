using System;
using ACE.Entity;
using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventOpponentStalemate;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// Chess opponent stalemate
    /// </summary>
    public class GameEventOpponentStalemate : GameEventMessage
    {
        public GameEventOpponentStalemate(Session session, ObjectGuid boardGuid, ChessColor color, bool stalemate)
            : base(GameEventType.OpponentStalemate, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(boardGuid.Full, color, stalemate)))
        {
            // Convert.ToInt32(stalemate): 1 = offering stalemate, 0 = retracting stalemate
        }
    }
}
