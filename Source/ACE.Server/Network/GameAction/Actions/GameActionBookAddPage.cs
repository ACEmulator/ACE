using System;

using BookAddPageMessage = ACE.Networking.Common.Messages.GameActions.GameActionBookAddPage;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionBookAddPage
    {
        [GameAction(GameActionType.BookAddPage)]
        public static void Handle(Session session, in BookAddPageMessage message)
        {
            var bookGuid = message.BookId;

            //Console.WriteLine($"0xAC - BookAddPage({bookGuid:X8})");

            session.Player.HandleActionBookAddPage(bookGuid);
        }
    }
}
