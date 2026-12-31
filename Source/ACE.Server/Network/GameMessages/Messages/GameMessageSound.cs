using ACE.Entity;
using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageSound;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageSound : GameMessage
    {
        public GameMessageSound(ObjectGuid guid, Sound soundId, float volume = 1.0f)
            : base(GameMessageOpcode.Sound, GameMessageGroup.SmartboxQueue, BuildMessage(new Definition(guid.Full, soundId, volume)))
        {
        }
    }
}
