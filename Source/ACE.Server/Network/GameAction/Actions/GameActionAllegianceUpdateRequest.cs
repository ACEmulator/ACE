using System;

using ACE.Server.Network.GameEvent.Events;

using AllegianceUpdateRequestMessage = ACE.Networking.Common.Messages.GameActions.GameActionAllegianceUpdateRequest;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionAllegianceUpdateRequest
    {
        [GameAction(GameActionType.AllegianceUpdateRequest)]
        public static void Handle(Session session, in AllegianceUpdateRequestMessage message)
        {
            var uiPanel = message.PanelOpen;

            var player = session.Player;

            var allegiance = player != null ? player.Allegiance : null;
            var allegianceNode = player != null ? player.AllegianceNode : null;

            var allegianceUpdate = new GameEventAllegianceUpdate(session, allegiance, allegianceNode);

            session.Network.EnqueueSend(allegianceUpdate, new GameEventAllegianceAllegianceUpdateDone(session));
        }
    }
}
