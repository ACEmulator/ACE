using System;

using BookPageDataMessage = ACE.Networking.Common.Messages.GameActions.GameActionBookPageData;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionBookPageData
    {
        [GameAction(GameActionType.BookPageData)]
        public static void Handle(Session session, in BookPageDataMessage message)
        {
            var bookGuid = message.BookId;
            var pageNum = message.Page;     // 0-based

            Console.WriteLine($"0xAE - BookPageData({bookGuid:X8}, {pageNum}) - unused?");

            session.Player.ReadBookPage(bookGuid, pageNum);
        }
    }
}
