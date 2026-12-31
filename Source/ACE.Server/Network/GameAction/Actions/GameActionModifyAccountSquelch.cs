using System;
using ACE.Common.Extensions;

using ModifyAccountSquelchMessage = ACE.Networking.Common.Messages.GameActions.GameActionModifyAccountSquelch;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionModifyAccountSquelch
    {
        [GameAction(GameActionType.ModifyAccountSquelch)]
        public static void Handle(Session session, in ModifyAccountSquelchMessage message)
        {
            var squelch = message.Squelch;
            var playerName = message.PlayerName;

            session.Player.SquelchManager.HandleActionModifyAccountSquelch(squelch, playerName);
        }
    }
}
