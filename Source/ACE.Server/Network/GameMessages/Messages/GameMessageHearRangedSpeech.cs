using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageHearRangedSpeech;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageHearRangedSpeech : GameMessage
    {
        public GameMessageHearRangedSpeech(string messageText, string senderName, uint senderID, float range, ChatMessageType chatMessageType)
            : base(GameMessageOpcode.HearRangedSpeech, GameMessageGroup.UIQueue, BuildMessage(new Definition(
                messageText,
                senderName,
                senderID,
                range,
                chatMessageType)))
        {
        }
    }
}
