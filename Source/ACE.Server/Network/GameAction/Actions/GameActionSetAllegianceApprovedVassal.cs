using ACE.Common.Extensions;

using SetAllegianceApprovedVassalMessage = ACE.Networking.Common.Messages.GameActions.GameActionSetAllegianceApprovedVassal;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionSetAllegianceApprovedVassal
    {
        [GameAction(GameActionType.SetAllegianceApprovedVassal)]
        public static void Handle(Session session, in SetAllegianceApprovedVassalMessage message)
        {
            var playerName = message.PlayerName;       // the approved vassal

            session.Player.HandleActionSetAllegianceApprovedVassal(playerName);
        }
    }
}
