using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageSound : GameMessage
    {
        public GameMessageSound(ObjectGuid guid, Sound soundId, float volume = 1.0f)
            : base(GameMessageOpcode.Sound, GameMessageGroup.SmartboxQueue, Build(guid, soundId, volume))
        {
        }

        private static byte[] Build(ObjectGuid guid, Sound soundId, float volume)
        {
            var writer = StartBuild(GameMessageOpcode.Sound);

            writer.WriteGuid(guid);
            writer.Write((uint)soundId);
            writer.Write(volume);

            return FinishBuild(writer);
        }
    }
}
