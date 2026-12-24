using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// An object makes a sound.
    /// </summary>
    /// <param name="Volume">From 0 to 1.</param>
    public readonly record struct GameMessageSound(uint ObjectId, Sound Sound, float Volume) : IGameMessage<GameMessageSound>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.Sound;

        public static GameMessageGroup Queue => GameMessageGroup.SmartboxQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Sound);
            writer.WriteSingle(Volume);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageSound message)
        {
            var objectId = reader.ReadUInt32();
            var sound = (Sound)reader.ReadUInt32();
            var volume = reader.ReadSingle();

            message = new GameMessageSound(objectId, sound, volume);

            return !reader.Failed;
        }
    }
}
