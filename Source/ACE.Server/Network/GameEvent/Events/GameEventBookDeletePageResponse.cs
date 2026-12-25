using System;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventBookDeletePageResponse;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventBookDeletePageResponse : GameEventMessage
    {
        public GameEventBookDeletePageResponse(Session session, uint bookGuid, int page, bool success)
            : base(GameEventType.BookDeletePageResponse, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(bookGuid, page, success)))
        {
            // page: 0-based
        }
    }
}
