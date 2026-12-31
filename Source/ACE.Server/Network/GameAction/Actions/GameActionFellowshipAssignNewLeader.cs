using FellowshipAssignNewLeaderMessage = ACE.Networking.Common.Messages.GameActions.GameActionFellowshipAssignNewLeader;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionFellowshipAssignNewLeader
    {
        [GameAction(GameActionType.FellowshipAssignNewLeader)]
        public static void Handle(Session session, in FellowshipAssignNewLeaderMessage message)
        {
            uint newLeaderID = message.PlayerId;

            session.Player.FellowshipNewLeader(newLeaderID);
        }
    }
}
