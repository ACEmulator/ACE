using TeleToPkArenaMessage = ACE.Networking.Common.Messages.GameActions.GameActionTeleToPkArena;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Teleports a player killer to the PK arena
    /// </summary>
    public static class GameActionTeleToPkArena
    {
        [GameAction(GameActionType.TeleToPkArena)]
        public static void Handle(Session session, in TeleToPkArenaMessage message)
        {
            session.Player.HandleActionTeleToPkArena();
        }
    }
}
