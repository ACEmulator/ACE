using ACE.Common.Extensions;

using SoulEmoteMessage = ACE.Networking.Common.Messages.GameActions.GameActionSoulEmote;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionSoulEmote
    {
        [GameAction(GameActionType.SoulEmote)]
        public static void Handle(Session session, in SoulEmoteMessage message)
        {
            var emote = message.Text;

            session.Player.HandleActionSoulEmote(emote);
        }
    }
}
