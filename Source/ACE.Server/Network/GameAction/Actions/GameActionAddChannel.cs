using ACE.Entity.Enum;

using AddChannelMessage = ACE.Networking.Common.Messages.GameActions.GameActionAddChannel;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionAddChannel
    {
        [GameAction(GameActionType.AddChannel)]
        public static void Handle(Session session, in AddChannelMessage message)
        {
            var chatChannelID = message.Channel;

            if (session.AccessLevel == AccessLevel.Player && !session.Player.IsAdvocate)
                return;

            if (session.Player.ChannelsAllowed.HasValue && session.Player.ChannelsAllowed.Value.HasFlag(chatChannelID))
            {
                if (session.Player.ChannelsActive.HasValue)
                    session.Player.ChannelsActive |= chatChannelID;
                else
                    session.Player.ChannelsActive = chatChannelID;
                session.Network.EnqueueSend(new GameEvent.Events.GameEventWeenieErrorWithString(session, WeenieErrorWithString.YouHaveEnteredThe_Channel, chatChannelID.ToString()));
            }
            else
                return;
        }
    }
}
