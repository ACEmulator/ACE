
using RemoveShortCutMessage = ACE.Networking.Common.Messages.GameActions.GameActionRemoveShortCut;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionRemoveShortcut
    {
        [GameAction(GameActionType.RemoveShortCut)]
        public static void Handle(Session session, in RemoveShortCutMessage message)
        {
            var index = message.Index;

            session.Player.HandleActionRemoveShortcut(index);
        }
    }
}
