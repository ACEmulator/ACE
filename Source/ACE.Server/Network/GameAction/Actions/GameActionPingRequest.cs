using ACE.Server.Network.GameEvent.Events;

using PingRequestMessage = ACE.Networking.Common.Messages.GameActions.GameActionPingRequest;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionPingRequest
    {
        [GameAction(GameActionType.PingRequest)]
        public static void Handle(Session session, in PingRequestMessage message)
        {
            session.Network.EnqueueSend(new GameEventPingResponse(session));
        }
    }
}