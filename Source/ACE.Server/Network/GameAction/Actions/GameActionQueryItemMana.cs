using ACE.Networking.Common;
using ACE.Networking.Common.GameAction;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionQueryItemMana
    {
        [GameAction(GameActionType.QueryItemMana)]
        public static void Handle(ClientMessage message, Session session)
        {
            uint objectGuid = message.Payload.ReadUInt32();

            session.Player.HandleActionQueryItemMana(objectGuid);
        }
    }
}
