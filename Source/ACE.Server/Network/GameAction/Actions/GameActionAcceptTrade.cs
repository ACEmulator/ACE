
using System;

using AcceptTradeMessage = ACE.Networking.Common.Messages.GameActions.GameActionAcceptTrade;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionAcceptTrade
    {
        [GameAction(GameActionType.AcceptTrade)]
        public static void Handle(Session session, in AcceptTradeMessage message)
        {
            session.Player.HandleActionAcceptTrade();
        }
    }
}
