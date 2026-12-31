using ACE.Server.Managers;

using FellowshipRecruitMessage = ACE.Networking.Common.Messages.GameActions.GameActionFellowshipRecruit;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionFellowshipRecruit
    {
        [GameAction(GameActionType.FellowshipRecruit)]
        public static void Handle(Session session, in FellowshipRecruitMessage message)
        {
            uint newMemberGuid = message.PlayerId;
            var newPlayer = PlayerManager.GetOnlinePlayer(newMemberGuid);

            session.Player.FellowshipRecruit(newPlayer);
        }
    }
}
