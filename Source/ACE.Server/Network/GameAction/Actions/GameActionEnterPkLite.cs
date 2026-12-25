using ACE.Common.Extensions;

using EnterPkLiteMessage = ACE.Networking.Common.Messages.GameActions.GameActionEnterPkLite;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionEnterPkLite
    {
        [GameAction(GameActionType.EnterPkLite)]
        public static void Handle(Session session, in EnterPkLiteMessage message)
        {
            session.Player.HandleActionEnterPkLite();
        }
    }
}
