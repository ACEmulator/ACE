using TeleToPklArenaMessage = ACE.Networking.Common.Messages.GameActions.GameActionTeleToPklArena;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Teleports a player killer lite to the PKLite arena
    /// </summary>
    public static class GameActionTeleToPklArena
    {
        [GameAction(GameActionType.TeleToPklArena)]
        public static void Handle(Session session, in TeleToPklArenaMessage message)
        {
            session.Player.HandleActionTeleToPklArena();
        }
    }
}
