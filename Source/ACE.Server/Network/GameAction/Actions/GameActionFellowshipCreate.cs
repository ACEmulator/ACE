using ACE.Common.Extensions;
using ACE.Server.Network.GameEvent.Events;

using FellowshipCreateMessage = ACE.Networking.Common.Messages.GameActions.GameActionFellowshipCreate;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionFellowshipCreate
    {
        [GameAction(GameActionType.FellowshipCreate)]
        public static void Handle(Session session, in FellowshipCreateMessage message)
        {
            var fellowshipName = message.Name;
            bool shareXp = message.ShareXp;

            session.Player.FellowshipCreate(fellowshipName, shareXp);
        }
    }
}
