using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Attacks something in melee.
    /// </summary>
    /// <param name="Power">From 0 to 1.</param>
    public readonly record struct GameActionTargetedMeleeAttack(uint TargetId, AttackHeight Height, float Power) : IGameAction<GameActionTargetedMeleeAttack>
    {
        public static GameActionType ActionType => GameActionType.TargetedMeleeAttack;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(TargetId);
            writer.WriteUInt32((uint)Height);
            writer.WriteSingle(Power);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionTargetedMeleeAttack message)
        {
            var targetId = reader.ReadUInt32();
            var height = (AttackHeight)reader.ReadUInt32();
            var power = reader.ReadSingle();

            message = new GameActionTargetedMeleeAttack(targetId, height, power);

            return !reader.Failed;
        }
    }
}
