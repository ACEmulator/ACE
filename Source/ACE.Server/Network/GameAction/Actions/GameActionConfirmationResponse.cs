using System;
using ACE.Entity.Enum;

using ConfirmationResponseMessage = ACE.Networking.Common.Messages.GameActions.GameActionConfirmationResponse;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionConfirmationResponse
    {
        [GameAction(GameActionType.ConfirmationResponse)]
        public static void Handle(Session session, in ConfirmationResponseMessage message)
        {
            var confirmType = (ConfirmationType)message.Type;
            var context = message.ContextId;
            var response = message.Accepted;

            session.Player.ConfirmationManager.HandleResponse(confirmType, context, response);
        }
    }
}
