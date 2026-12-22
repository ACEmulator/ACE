using ACE.Common.Extensions;

using SetAllegianceNameMessage = ACE.Networking.Common.Messages.GameActions.GameActionSetAllegianceName;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionSetAllegianceName
    {
        [GameAction(GameActionType.SetAllegianceName)]
        public static void Handle(Session session, in SetAllegianceNameMessage message)
        {
            var allegianceName = message.Name;

            session.Player.HandleActionSetAllegianceName(allegianceName);
        }
    }
}
