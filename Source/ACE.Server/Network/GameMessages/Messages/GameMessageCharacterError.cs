using ACE.Server.Network.Enum;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageCharacterError;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageCharacterError : GameMessage
    {
        public GameMessageCharacterError(CharacterError error)
            : base(GameMessageOpcode.CharacterError, GameMessageGroup.UIQueue, BuildMessage(new Definition((ACE.Networking.Common.Messages.CharacterError)(uint)error)))
        {
        }
    }
}
