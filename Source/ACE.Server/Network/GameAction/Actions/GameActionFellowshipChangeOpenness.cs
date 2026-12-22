
using FellowshipChangeOpennessMessage = ACE.Networking.Common.Messages.GameActions.GameActionFellowshipChangeOpenness;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionFellowshipChangeOpenness
    {
        [GameAction(GameActionType.FellowshipChangeOpenness)]
        public static void Handle(Session session, in FellowshipChangeOpennessMessage message)
        {
            var isOpen = message.Open;

            session.Player.HandleActionFellowshipChangeOpenness(isOpen);
        }
    }
}
