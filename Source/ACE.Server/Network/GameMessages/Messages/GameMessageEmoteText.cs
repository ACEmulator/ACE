using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageEmoteText;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageEmoteText : GameMessage
    {
        public GameMessageEmoteText(uint senderId, string senderName, string emoteText)
            : base(GameMessageOpcode.EmoteText, GameMessageGroup.UIQueue, BuildMessage(new Definition(senderId, senderName, emoteText)))
        {
        }
    }
}
