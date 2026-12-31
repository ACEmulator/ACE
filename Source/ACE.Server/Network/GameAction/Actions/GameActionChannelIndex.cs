using ACE.Server.Network.GameEvent.Events;

using IndexChannelsMessage = ACE.Networking.Common.Messages.GameActions.GameActionIndexChannels;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionChannelIndex
    {
        [GameAction(GameActionType.IndexChannels)]
        public static void Handle(Session session, in IndexChannelsMessage message)
        {
            // Probably need some IsAdvocate and IsSentinel type thing going on here as well. leaving for now
            if (!session.Player.IsAdmin && !session.Player.IsArch && !session.Player.IsPsr)
                return;

            session.Network.EnqueueSend(new GameEventChannelIndex(session));
        }
    }
}