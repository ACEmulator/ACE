using ACE.Common.Extensions;

using SetAllegianceOfficerTitleMessage = ACE.Networking.Common.Messages.GameActions.GameActionSetAllegianceOfficerTitle;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionSetAllegianceOfficerTitle
    {
        [GameAction(GameActionType.SetAllegianceOfficerTitle)]
        public static void Handle(Session session, in SetAllegianceOfficerTitleMessage message)
        {
            var level = message.Level;
            var title = message.Title;

            session.Player.HandleActionSetAllegianceOfficerTitle(level, title);
        }
    }
}
