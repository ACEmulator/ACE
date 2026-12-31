using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageCharacterEnterWorldServerReady;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageCharacterEnterWorldServerReady : GameMessage
    {
        public GameMessageCharacterEnterWorldServerReady()
            : base(GameMessageOpcode.CharacterEnterWorldServerReady, GameMessageGroup.UIQueue, BuildMessage(new Definition()))
        {
        }
    }
}
