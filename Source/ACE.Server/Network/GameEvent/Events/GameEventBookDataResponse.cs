using System.Collections.Generic;

using ACE.Entity.Models;
using ACE.Networking.Common.Messages.Structures;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventBookDataResponse;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventBookDataResponse : GameEventMessage
    {
        public GameEventBookDataResponse(Session session, uint bookID, int maxChars, int maxPages, List<PropertiesBookPageData> pageData, string inscription, uint authorId, string authorName, bool ignoreAuthor)
            : base(GameEventType.BookDataResponse, GameMessageGroup.UIQueue, session, Build(session, bookID, maxChars, maxPages, pageData, inscription, authorId, authorName, ignoreAuthor))
        {
        }

        private static byte[] Build(Session session, uint bookID, int maxChars, int maxPages, List<PropertiesBookPageData> pageData, string inscription, uint authorId, string authorName, bool ignoreAuthor)
        {
            // Check if player is admin and hide AuthorAccount if not. Potential security hole if we are sending out account usernames.
            var showAccount = session.Player.IsAdmin || session.Player.IsSentinel || session.Player.IsEnvoy || session.Player.IsArch || session.Player.IsPsr;

            // PageText will always be null for this event.
            var pages = pageData.ConvertAll(p => new PageData(p.AuthorId, p.AuthorName, showAccount ? p.AuthorAccount : "beer good", ignoreAuthor, p.PageText));

            // PCAPs show the two page numbers were always the same regardless of if the pages were filled or blank.
            return BuildEvent(session, new Definition(bookID, maxPages, maxPages, maxChars, pages, inscription, authorId != 0xFFFFFFFF ? authorId : 0, authorName));
        }
    }
}
