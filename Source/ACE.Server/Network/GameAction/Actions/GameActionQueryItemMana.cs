
using QueryItemManaMessage = ACE.Networking.Common.Messages.GameActions.GameActionQueryItemMana;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionQueryItemMana
    {
        [GameAction(GameActionType.QueryItemMana)]
        public static void Handle(Session session, in QueryItemManaMessage message)
        {
            uint objectGuid = message.ObjectId;

            session.Player.HandleActionQueryItemMana(objectGuid);
        }
    }
}
