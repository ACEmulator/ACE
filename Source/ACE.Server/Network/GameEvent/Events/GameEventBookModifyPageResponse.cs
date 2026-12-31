using System;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventBookModifyPageResponse;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventBookModifyPageResponse : GameEventMessage
    {
        public GameEventBookModifyPageResponse(Session session, uint bookGuid, int page, bool success)
            : base(GameEventType.BookModifyPageResponse, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(bookGuid, page, success)))
        {
            // page: 0-based
        }
    }
}
