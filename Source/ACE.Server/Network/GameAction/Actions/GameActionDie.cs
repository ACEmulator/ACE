
using SuicideMessage = ACE.Networking.Common.Messages.GameActions.GameActionSuicide;

namespace ACE.Server.Network.GameAction.Actions
{
    // Death feels is less morbid then suicide as a human, used "Die" instead.
    public static class GameActionDie
    {
        [GameAction(GameActionType.Suicide)]
        public static void Handle(Session session, in SuicideMessage message)
        {
            session.Player.HandleActionDie();
        }
    }
}
