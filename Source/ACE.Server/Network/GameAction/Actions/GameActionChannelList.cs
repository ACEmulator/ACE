using ACE.Entity.Enum;
using ACE.Server.Network.GameEvent.Events;

using ListChannelsMessage = ACE.Networking.Common.Messages.GameActions.GameActionListChannels;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionChannelList
    {
        [GameAction(GameActionType.ListChannels)]
        public static void Handle(Session session, in ListChannelsMessage message)
        {
            var chatChannelID = message.Channel;

            if (session.AccessLevel == AccessLevel.Player && !session.Player.IsAdvocate)
                return;

            if (session.Player.ChannelsAllowed.HasValue && session.Player.ChannelsAllowed.Value.HasFlag(chatChannelID))
                session.Network.EnqueueSend(new GameEventChannelList(session, chatChannelID));
        }
    }
}
