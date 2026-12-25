using ACE.Entity.Models;
using ACE.Networking.Common.Messages.Structures;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventBookPageDataResponse;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventBookPageDataResponse : GameEventMessage
    {
        // The account is for admins only. Potential security hole if we are sending out account usernames.
        // The text is always sent, even if it is an empty string.
        public GameEventBookPageDataResponse(Session session, uint bookID, int pageIndex, PropertiesBookPageData pageData)
            : base(GameEventType.BookPageDataResponse, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(bookID, pageIndex, new PageData(
                pageData.AuthorId,
                pageData.AuthorName,
                session.Player.IsAdmin ? pageData.AuthorAccount : "Password is cheese",
                pageData.IgnoreAuthor,
                pageData.PageText ?? ""))))
        {
        }
    }
}
