using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The player was hit.
    /// </summary>
    /// <param name="Percent">The damage as a part of the player's health, from 0 to 1.</param>
    /// <param name="Location">Where on the body.</param>
    public readonly record struct GameEventDefenderNotification(
        string AttackerName,
        DamageType DamageType,
        double Percent,
        uint Damage,
        DamageLocation Location,
        bool CriticalHit,
        AttackConditions AttackConditions) : IGameEvent<GameEventDefenderNotification>
    {
        public static GameEventType EventType => GameEventType.DefenderNotification;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(AttackerName);
            writer.WriteUInt32((uint)DamageType);
            writer.WriteDouble(Percent);
            writer.WriteUInt32(Damage);
            writer.WriteUInt32((uint)Location);
            writer.WriteUInt32((uint)(CriticalHit ? 1 : 0));
            writer.WriteUInt64((ulong)AttackConditions);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventDefenderNotification message)
        {
            var attackerName = reader.ReadString16();
            var damageType = (DamageType)reader.ReadUInt32();
            var percent = reader.ReadDouble();
            var damage = reader.ReadUInt32();
            var location = (DamageLocation)reader.ReadUInt32();
            var criticalHit = reader.ReadUInt32() != 0;
            var attackConditions = (AttackConditions)reader.ReadUInt64();

            message = new GameEventDefenderNotification(attackerName, damageType, percent, damage, location, criticalHit, attackConditions);

            return !reader.Failed;
        }
    }
}
