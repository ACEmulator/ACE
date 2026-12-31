
using FellowshipQuitMessage = ACE.Networking.Common.Messages.GameActions.GameActionFellowshipQuit;

namespace ACE.Server.Network.GameAction.Actions
{
    public class GameActionFellowshipQuit
    {
        [GameAction(GameActionType.FellowshipQuit)]
        public static void Handle(Session session, in FellowshipQuitMessage message)
        {
            bool disbandFellowship = message.Disband;

            session.Player.FellowshipQuit(disbandFellowship);
        }
    }
}
