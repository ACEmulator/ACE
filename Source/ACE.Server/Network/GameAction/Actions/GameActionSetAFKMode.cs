using System;

using SetAfkModeMessage = ACE.Networking.Common.Messages.GameActions.GameActionSetAfkMode;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionSetAFKMode
    {
        [GameAction(GameActionType.SetAfkMode)]
        public static void Handle(Session session, in SetAfkModeMessage message)
        {
            var afk = message.Afk;

            session.Player.HandleActionSetAFKMode(afk);
        }
    }
}
