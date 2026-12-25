using System;

using BookDeletePageMessage = ACE.Networking.Common.Messages.GameActions.GameActionBookDeletePage;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionBookDeletePage
    {
        [GameAction(GameActionType.BookDeletePage)]
        public static void Handle(Session session, in BookDeletePageMessage message)
        {
            uint bookGuid = message.BookId;
            int page = message.Page;    // 0-based

            //Console.WriteLine($"0xAD - BookDeletePage({bookGuid:X8}, {page + 1})");

            session.Player.HandleActionBookDeletePage(bookGuid, page);
        }
    }
}
