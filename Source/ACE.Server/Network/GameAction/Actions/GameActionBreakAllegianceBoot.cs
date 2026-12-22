using System;
using ACE.Common.Extensions;

using BreakAllegianceBootMessage = ACE.Networking.Common.Messages.GameActions.GameActionBreakAllegianceBoot;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionBreakAllegianceBoot
    {
        [GameAction(GameActionType.BreakAllegianceBoot)]
        public static void Handle(Session session, in BreakAllegianceBootMessage message)
        {
            var playerName = message.PlayerName;
            var accountBoot = message.AccountBoot;

            session.Player.HandleActionBreakAllegianceBoot(playerName, accountBoot);
        }
    }
}
