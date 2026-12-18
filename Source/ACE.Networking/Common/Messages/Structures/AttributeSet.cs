using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// The attributes and the vitals of a character. One that is null is not sent, and the flags that say which follow are made from which of them are set.<para />
    /// retail: AttributeCache::Pack, AttributeCache::UnPack
    /// </summary>
    public readonly record struct AttributeSet(
        AttributeState? Strength,
        AttributeState? Endurance,
        AttributeState? Quickness,
        AttributeState? Coordination,
        AttributeState? Focus,
        AttributeState? Self,
        VitalState? Health,
        VitalState? Stamina,
        VitalState? Mana) : IMessageStructure<AttributeSet>
    {
        public static int MinSize => 4;

        public void Write(ref MessageWriter writer)
        {
            var flags = AttributeCache.Undef;

            if (Strength != null)
                flags |= AttributeCache.Strength;

            if (Endurance != null)
                flags |= AttributeCache.Endurance;

            if (Quickness != null)
                flags |= AttributeCache.Quickness;

            if (Coordination != null)
                flags |= AttributeCache.Coordination;

            if (Focus != null)
                flags |= AttributeCache.Focus;

            if (Self != null)
                flags |= AttributeCache.Self;

            if (Health != null)
                flags |= AttributeCache.Health;

            if (Stamina != null)
                flags |= AttributeCache.Stamina;

            if (Mana != null)
                flags |= AttributeCache.Mana;

            writer.WriteUInt32((uint)flags);

            if (Strength != null)
                Strength.GetValueOrDefault().Write(ref writer);

            if (Endurance != null)
                Endurance.GetValueOrDefault().Write(ref writer);

            if (Quickness != null)
                Quickness.GetValueOrDefault().Write(ref writer);

            if (Coordination != null)
                Coordination.GetValueOrDefault().Write(ref writer);

            if (Focus != null)
                Focus.GetValueOrDefault().Write(ref writer);

            if (Self != null)
                Self.GetValueOrDefault().Write(ref writer);

            if (Health != null)
                Health.GetValueOrDefault().Write(ref writer);

            if (Stamina != null)
                Stamina.GetValueOrDefault().Write(ref writer);

            if (Mana != null)
                Mana.GetValueOrDefault().Write(ref writer);
        }

        public static AttributeSet Read(ref MessageReader reader)
        {
            var flags = (AttributeCache)reader.ReadUInt32();

            if ((flags & ~AttributeCache.Full) != 0)
                reader.Fail();

            AttributeState? strength = (flags & AttributeCache.Strength) != 0 ? AttributeState.Read(ref reader) : null;
            AttributeState? endurance = (flags & AttributeCache.Endurance) != 0 ? AttributeState.Read(ref reader) : null;
            AttributeState? quickness = (flags & AttributeCache.Quickness) != 0 ? AttributeState.Read(ref reader) : null;
            AttributeState? coordination = (flags & AttributeCache.Coordination) != 0 ? AttributeState.Read(ref reader) : null;
            AttributeState? focus = (flags & AttributeCache.Focus) != 0 ? AttributeState.Read(ref reader) : null;
            AttributeState? self = (flags & AttributeCache.Self) != 0 ? AttributeState.Read(ref reader) : null;
            VitalState? health = (flags & AttributeCache.Health) != 0 ? VitalState.Read(ref reader) : null;
            VitalState? stamina = (flags & AttributeCache.Stamina) != 0 ? VitalState.Read(ref reader) : null;
            VitalState? mana = (flags & AttributeCache.Mana) != 0 ? VitalState.Read(ref reader) : null;

            return new AttributeSet(strength, endurance, quickness, coordination, focus, self, health, stamina, mana);
        }
    }
}
