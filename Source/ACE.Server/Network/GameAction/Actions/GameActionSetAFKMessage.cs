using ACE.Common.Extensions;

using SetAfkMessageMessage = ACE.Networking.Common.Messages.GameActions.GameActionSetAfkMessage;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionSetAFKMessage
    {
        [GameAction(GameActionType.SetAfkMessage)]
        public static void Handle(Session session, in SetAfkMessageMessage message)
        {
            var msg = message.Text;

            session.Player.HandleActionSetAFKMessage(msg);
        }
    }
}
