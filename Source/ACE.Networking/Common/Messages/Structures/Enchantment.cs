using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A spell that is at work on an object, or a cooldown.<para />
    /// retail: Enchantment::Pack, Enchantment::UnPack
    /// </summary>
    /// <param name="Layer">Tells apart the enchantments of the same spell on an object.</param>
    /// <param name="Duration">In seconds. Negative for one that doesn't end.</param>
    /// <param name="CasterId">The object that cast it, which can be an item.</param>
    /// <param name="StatModType">What kind of value it changes, and how.</param>
    /// <param name="StatModKey">Which value of that kind.</param>
    /// <param name="SpellSetId">The equipment set that it comes from. Null when the enchantment says that it has none, and then it isn't sent.</param>
    public readonly record struct Enchantment(
        ushort SpellId,
        ushort Layer,
        SpellCategory SpellCategory,
        uint PowerLevel,
        double StartTime,
        double Duration,
        uint CasterId,
        float DegradeModifier,
        float DegradeLimit,
        double LastTimeDegraded,
        EnchantmentTypeFlags StatModType,
        uint StatModKey,
        float StatModValue,
        uint? SpellSetId) : IMessageStructure<Enchantment>
    {
        public static int MinSize => 60;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt16(SpellId);
            writer.WriteUInt16(Layer);
            writer.WriteUInt16((ushort)SpellCategory);
            writer.WriteUInt16((ushort)(SpellSetId != null ? 1 : 0));
            writer.WriteUInt32(PowerLevel);
            writer.WriteDouble(StartTime);
            writer.WriteDouble(Duration);
            writer.WriteUInt32(CasterId);
            writer.WriteSingle(DegradeModifier);
            writer.WriteSingle(DegradeLimit);
            writer.WriteDouble(LastTimeDegraded);
            writer.WriteUInt32((uint)StatModType);
            writer.WriteUInt32(StatModKey);
            writer.WriteSingle(StatModValue);

            if (SpellSetId != null)
                writer.WriteUInt32(SpellSetId.Value);
        }

        public static Enchantment Read(ref MessageReader reader)
        {
            var spellId = reader.ReadUInt16();
            var layer = reader.ReadUInt16();
            var spellCategory = (SpellCategory)reader.ReadUInt16();
            var hasSpellSetId = reader.ReadUInt16() != 0;
            var powerLevel = reader.ReadUInt32();
            var startTime = reader.ReadDouble();
            var duration = reader.ReadDouble();
            var casterId = reader.ReadUInt32();
            var degradeModifier = reader.ReadSingle();
            var degradeLimit = reader.ReadSingle();
            var lastTimeDegraded = reader.ReadDouble();
            var statModType = (EnchantmentTypeFlags)reader.ReadUInt32();
            var statModKey = reader.ReadUInt32();
            var statModValue = reader.ReadSingle();
            var spellSetId = hasSpellSetId ? reader.ReadUInt32() : (uint?)null;

            return new Enchantment(spellId, layer, spellCategory, powerLevel, startTime, duration, casterId, degradeModifier, degradeLimit, lastTimeDegraded, statModType, statModKey, statModValue, spellSetId);
        }
    }
}
