using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageSoulEmote;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageSoulEmote : GameMessage
    {
        public GameMessageSoulEmote(uint senderId, string senderName, string emoteText)
            : base(GameMessageOpcode.SoulEmote, GameMessageGroup.UIQueue, BuildMessage(new Definition(senderId, senderName, emoteText)))
        {
        }
    }
}
