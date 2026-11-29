using ACE.Networking.Common;
using ACE.Networking.Common.GameAction;

namespace ACE.Server.Network.GameAction.Actions
{
    /// <summary>
    /// Teleports a player killer to the PK arena
    /// </summary>
    public static class GameActionTeleToPkArena
    {
        [GameAction(GameActionType.TeleToPkArena)]
        public static void Handle(ClientMessage message, Session session)
        {
            session.Player.HandleActionTeleToPkArena();
        }
    }
}
