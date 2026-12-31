using ACE.Common.Extensions;

using AllegianceInfoRequestMessage = ACE.Networking.Common.Messages.GameActions.GameActionAllegianceInfoRequest;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Requests allegiance info for a player
    /// </summary>
    public static class GameActionAllegianceInfoRequest
    {
        [GameAction(GameActionType.AllegianceInfoRequest)]
        public static void Handle(Session session, in AllegianceInfoRequestMessage message)
        {
            var playerName = message.PlayerName;

            session.Player.HandleActionAllegianceInfoRequest(playerName);
        }
    }
}
