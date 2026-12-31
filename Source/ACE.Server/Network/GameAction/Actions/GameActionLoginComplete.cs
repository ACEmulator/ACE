
using LoginCompleteMessage = ACE.Networking.Common.Messages.GameActions.GameActionLoginComplete;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionLoginComplete
    {
        /// <summary>
        /// This is called when the client player exits portal space
        /// It includes initial login, as well as portaling / teleporting
        /// </summary>
        [GameAction(GameActionType.LoginComplete)]
        public static void Handle(Session session, in LoginCompleteMessage message)
        {
            session.Player.OnTeleportComplete();

            if (!session.Player.FirstEnterWorldDone)
            {
                session.Player.FirstEnterWorldDone = true;
                session.Player.SendPropertyUpdatesAndOverrides();
            }
        }
    }
}
