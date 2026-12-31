using System;
using ACE.Common.Extensions;

using AllegianceChatGagMessage = ACE.Networking.Common.Messages.GameActions.GameActionAllegianceChatGag;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionAllegianceChatGag
    {
        [GameAction(GameActionType.AllegianceChatGag)]
        public static void Handle(Session session, in AllegianceChatGagMessage message)
        {
            var playerName = message.PlayerName;
            var enabled = message.Gagged;

            session.Player.HandleActionAllegianceChatGag(playerName, enabled);
        }
    }
}
