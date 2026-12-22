using ACE.Common.Extensions;

using SetMotdMessage = ACE.Networking.Common.Messages.GameActions.GameActionSetMotd;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionSetMotd
    {
        [GameAction(GameActionType.SetMotd)]
        public static void Handle(Session session, in SetMotdMessage message)
        {
            var motd = message.Text;

            session.Player.HandleActionSetMotd(motd);
        }
    }
}
