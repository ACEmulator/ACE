using FinishBarberMessage = ACE.Networking.Common.Messages.GameActions.GameActionFinishBarber;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionFinishBarber
    {
        [GameAction(GameActionType.FinishBarber)]
        public static void Handle(Session session, in FinishBarberMessage message)
        {
            session.Player.HandleActionFinishBarber(in message);
        }
    }
}
