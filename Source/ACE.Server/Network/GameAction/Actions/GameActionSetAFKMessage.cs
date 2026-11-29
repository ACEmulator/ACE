using ACE.Common.Extensions;
using ACE.Networking.Common;
using ACE.Networking.Common.GameAction;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionSetAFKMessage
    {
        [GameAction(GameActionType.SetAfkMessage)]
        public static void Handle(ClientMessage message, Session session)
        {
            var msg = message.Payload.ReadString16L();

            session.Player.HandleActionSetAFKMessage(msg);
        }
    }
}
