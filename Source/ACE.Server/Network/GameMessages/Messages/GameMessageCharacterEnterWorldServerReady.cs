using ACE.Networking.Common;
using ACE.Networking.Common.GameMessages;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageCharacterEnterWorldServerReady : GameMessage
    {
        public GameMessageCharacterEnterWorldServerReady()
            : base(GameMessageOpcode.CharacterEnterWorldServerReady, GameMessageGroup.UIQueue, 4)
        {
        }
    }
}
