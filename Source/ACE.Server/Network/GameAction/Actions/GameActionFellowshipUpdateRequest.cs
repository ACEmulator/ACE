using System;

using FellowshipUpdateRequestMessage = ACE.Networking.Common.Messages.GameActions.GameActionFellowshipUpdateRequest;

namespace ACE.Server.Network.GameAction.Actions
{
    public class GameActionFellowshipUpdateRequest
    {
        [GameAction(GameActionType.FellowshipUpdateRequest)]
        public static void Handle(Session session, in FellowshipUpdateRequestMessage message)
        {
            // indicates if fellowship panel on client is visible
            var panelOpen = message.PanelOpen;

            session.Player.HandleFellowshipUpdateRequest(panelOpen);
        }
    }
}
