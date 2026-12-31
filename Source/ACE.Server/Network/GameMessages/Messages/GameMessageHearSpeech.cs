using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageHearSpeech;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageHearSpeech : GameMessage
    {
        public GameMessageHearSpeech(string messageText, string senderName, uint senderID, ChatMessageType chatMessageType)
            : base(GameMessageOpcode.HearSpeech, GameMessageGroup.UIQueue, BuildMessage(new Definition(messageText, senderName, senderID, chatMessageType)))
        {
        }
    }
}
