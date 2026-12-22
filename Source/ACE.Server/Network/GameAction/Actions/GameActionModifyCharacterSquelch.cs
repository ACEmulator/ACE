using System;
using ACE.Common.Extensions;
using ACE.Entity.Enum;

using ModifyCharacterSquelchMessage = ACE.Networking.Common.Messages.GameActions.GameActionModifyCharacterSquelch;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionModifyCharacterSquelch
    {
        [GameAction(GameActionType.ModifyCharacterSquelch)]
        public static void Handle(Session session, in ModifyCharacterSquelchMessage message)
        {
            var squelch = message.Squelch;
            var playerGuid = message.PlayerId;
            var playerName = message.PlayerName;
            var messageType = message.Type;

            session.Player.SquelchManager.HandleActionModifyCharacterSquelch(squelch, playerGuid, playerName, messageType);
        }
    }
}
