
using TitleSetMessage = ACE.Networking.Common.Messages.GameActions.GameActionTitleSet;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionSetTitle
    {
        [GameAction(GameActionType.TitleSet)]
        public static void Handle(Session session, in TitleSetMessage message)
        {
            var title = message.TitleId;

            session.Player.HandleActionSetTitle(title);
        }
    }
}
