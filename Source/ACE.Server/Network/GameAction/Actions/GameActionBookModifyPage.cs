using System;
using ACE.Common.Extensions;

using BookModifyPageMessage = ACE.Networking.Common.Messages.GameActions.GameActionBookModifyPage;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionBookModifyPage
    {
        [GameAction(GameActionType.BookModifyPage)]
        public static void Handle(Session session, in BookModifyPageMessage message)
        {
            var bookGuid = message.BookId;
            var page = message.Page;    // 0-based
            var text = message.Text;

            //Console.WriteLine($"0xAB - BookModifyPage({bookGuid:X8}, {page + 1}, {text})");

            session.Player.HandleActionBookModifyPage(bookGuid, page, text);
        }
    }
}
