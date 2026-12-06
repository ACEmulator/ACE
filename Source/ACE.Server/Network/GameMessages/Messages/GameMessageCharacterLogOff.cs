using ACE.Networking.Common;
using ACE.Networking.Common.GameMessages;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageCharacterLogOff : GameMessage
    {
        public GameMessageCharacterLogOff() : base(GameMessageOpcode.CharacterLogOff, GameMessageGroup.UIQueue, 4)
        {
        }
    }
}
