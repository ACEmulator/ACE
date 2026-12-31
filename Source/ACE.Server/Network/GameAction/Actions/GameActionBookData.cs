using System;

using BookDataMessage = ACE.Networking.Common.Messages.GameActions.GameActionBookData;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionBookData
    {
        [GameAction(GameActionType.BookData)]
        public static void Handle(Session session, in BookDataMessage message)
        {
            var bookGuid = message.BookId;

            //Console.WriteLine($"0xAA - BookData({bookGuid:X8}) - unused?");

            session.Player.ReadBook(bookGuid);
        }
    }
}
