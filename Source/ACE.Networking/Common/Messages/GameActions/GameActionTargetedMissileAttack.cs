using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Shoots or throws at something.
    /// </summary>
    /// <param name="Accuracy">From 0 to 1.</param>
    public readonly record struct GameActionTargetedMissileAttack(uint TargetId, AttackHeight Height, float Accuracy) : IGameAction<GameActionTargetedMissileAttack>
    {
        public static GameActionType ActionType => GameActionType.TargetedMissileAttack;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(TargetId);
            writer.WriteUInt32((uint)Height);
            writer.WriteSingle(Accuracy);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionTargetedMissileAttack message)
        {
            var targetId = reader.ReadUInt32();
            var height = (AttackHeight)reader.ReadUInt32();
            var accuracy = reader.ReadSingle();

            message = new GameActionTargetedMissileAttack(targetId, height, accuracy);

            return !reader.Failed;
        }
    }
}
