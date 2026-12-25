using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageServerMessage;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageSystemChat : GameMessage
    {
        public GameMessageSystemChat(string message, ChatMessageType chatMessageType)
            : base(GameMessageOpcode.ServerMessage, GameMessageGroup.UIQueue, BuildMessage(new Definition(message, chatMessageType)))
        {
        }
    }
}
