using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// What a weapon does.<para />
    /// retail: WeaponProfile::Pack
    /// </summary>
    /// <param name="Time">How slow it is.</param>
    /// <param name="Skill">The skill that it is used with.</param>
    /// <param name="Damage">The most that it does.</param>
    /// <param name="DamageVariance">How far below the most its damage can fall, as a part of it.</param>
    /// <param name="Offense">What it multiplies its wielder's attack skill by.</param>
    public readonly record struct WeaponProfile(
        DamageType DamageType,
        uint Time,
        Skill Skill,
        uint Damage,
        double DamageVariance,
        double DamageModifier,
        double Length,
        double MaxVelocity,
        double Offense,
        uint MaxVelocityEstimated) : IMessageStructure<WeaponProfile>
    {
        public static int MinSize => 60;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)DamageType);
            writer.WriteUInt32(Time);
            writer.WriteUInt32((uint)Skill);
            writer.WriteUInt32(Damage);
            writer.WriteDouble(DamageVariance);
            writer.WriteDouble(DamageModifier);
            writer.WriteDouble(Length);
            writer.WriteDouble(MaxVelocity);
            writer.WriteDouble(Offense);
            writer.WriteUInt32(MaxVelocityEstimated);
        }

        public static WeaponProfile Read(ref MessageReader reader)
        {
            var damageType = (DamageType)reader.ReadUInt32();
            var time = reader.ReadUInt32();
            var skill = (Skill)reader.ReadUInt32();
            var damage = reader.ReadUInt32();
            var damageVariance = reader.ReadDouble();
            var damageModifier = reader.ReadDouble();
            var length = reader.ReadDouble();
            var maxVelocity = reader.ReadDouble();
            var offense = reader.ReadDouble();
            var maxVelocityEstimated = reader.ReadUInt32();

            return new WeaponProfile(damageType, time, skill, damage, damageVariance, damageModifier, length, maxVelocity, offense, maxVelocityEstimated);
        }
    }
}
