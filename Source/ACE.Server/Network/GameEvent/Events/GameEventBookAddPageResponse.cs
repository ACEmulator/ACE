using System;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventBookAddPageResponse;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventBookAddPageResponse : GameEventMessage
    {
        public GameEventBookAddPageResponse(Session session, uint bookGuid, int page, bool success)
            : base(GameEventType.BookAddPageResponse, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(bookGuid, page, success)))
        {
            // page: 0-based
        }
    }
}
