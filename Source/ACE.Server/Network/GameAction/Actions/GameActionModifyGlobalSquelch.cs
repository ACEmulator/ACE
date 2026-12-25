using System;
using ACE.Entity.Enum;

using ModifyGlobalSquelchMessage = ACE.Networking.Common.Messages.GameActions.GameActionModifyGlobalSquelch;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Changes the global filters, /filter -type as well as /chat and /notell
    /// </summary>
    public static class GameActionModifyGlobalSquelch
    {
        [GameAction(GameActionType.ModifyGlobalSquelch)]
        public static void Handle(Session session, in ModifyGlobalSquelchMessage message)
        {
            var squelch = message.Squelch;
            var messageType = message.Type;

            session.Player.SquelchManager.HandleActionModifyGlobalSquelch(squelch, messageType);
        }
    }
}
