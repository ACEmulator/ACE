using ACE.Common.Extensions;

using EmoteMessage = ACE.Networking.Common.Messages.GameActions.GameActionEmote;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionEmote
    {
        [GameAction(GameActionType.Emote)]
        public static void Handle(Session session, in EmoteMessage message)
        {
            var emote = message.Text;

            session.Player.HandleActionEmote(emote);
        }
    }
}
