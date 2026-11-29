using ACE.Networking.Common;
using ACE.Networking.Common.GameAction;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionClearAllegianceOfficerTitles
    {
        [GameAction(GameActionType.ClearAllegianceOfficerTitles)]
        public static void Handle(ClientMessage message, Session session)
        {
            session.Player.HandleActionClearAllegianceOfficerTitles();
        }
    }
}
