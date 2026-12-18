using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The player hit something.
    /// </summary>
    /// <param name="Percent">The damage as a part of the health of the one hit, from 0 to 1.</param>
    public readonly record struct GameEventAttackerNotification(
        string DefenderName,
        DamageType DamageType,
        double Percent,
        uint Damage,
        bool CriticalHit,
        AttackConditions AttackConditions) : IGameEvent<GameEventAttackerNotification>
    {
        public static GameEventType EventType => GameEventType.AttackerNotification;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(DefenderName);
            writer.WriteUInt32((uint)DamageType);
            writer.WriteDouble(Percent);
            writer.WriteUInt32(Damage);
            writer.WriteUInt32((uint)(CriticalHit ? 1 : 0));
            writer.WriteUInt64((ulong)AttackConditions);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventAttackerNotification message)
        {
            var defenderName = reader.ReadString16();
            var damageType = (DamageType)reader.ReadUInt32();
            var percent = reader.ReadDouble();
            var damage = reader.ReadUInt32();
            var criticalHit = reader.ReadUInt32() != 0;
            var attackConditions = (AttackConditions)reader.ReadUInt64();

            message = new GameEventAttackerNotification(defenderName, damageType, percent, damage, criticalHit, attackConditions);

            return !reader.Failed;
        }
    }
}
