using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// An object plays one of its scripts: a visual effect, most often.
    /// </summary>
    /// <param name="Speed">1 is the usual speed.</param>
    public readonly record struct GameMessagePlayEffect(uint ObjectId, PlayScript Script, float Speed) : IGameMessage<GameMessagePlayEffect>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PlayEffect;

        public static GameMessageGroup Queue => GameMessageGroup.SmartboxQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)Script);
            writer.WriteSingle(Speed);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePlayEffect message)
        {
            var objectId = reader.ReadUInt32();
            var script = (PlayScript)reader.ReadUInt32();
            var speed = reader.ReadSingle();

            message = new GameMessagePlayEffect(objectId, script, speed);

            return !reader.Failed;
        }
    }
}
