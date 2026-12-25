using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageCharacterLogOff;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageCharacterLogOff : GameMessage
    {
        public GameMessageCharacterLogOff()
            : base(GameMessageOpcode.CharacterLogOff, GameMessageGroup.UIQueue, BuildMessage(new Definition()))
        {
        }
    }
}
