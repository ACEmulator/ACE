using TeleToMarketPlaceMessage = ACE.Networking.Common.Messages.GameActions.GameActionTeleToMarketPlace;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionTeleToMarketPlace
    {
        [GameAction(GameActionType.TeleToMarketPlace)]
        public static void Handle(Session session, in TeleToMarketPlaceMessage clientMessage)
        {
            session.Player.HandleActionTeleToMarketPlace();
        }
    }
}
