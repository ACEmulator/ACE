using System.Collections.Generic;

using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// Everything that acts on a character. A part that is null is not sent, and the flags that say which follow are made from which of them are set.<para />
    /// retail: CEnchantmentRegistry::Pack, CEnchantmentRegistry::UnPack
    /// </summary>
    public readonly record struct EnchantmentRegistry : IMessageStructure<EnchantmentRegistry>
    {
        public static int MinSize => 4;

        /// <summary>
        /// The spells that multiply a value.
        /// </summary>
        public IReadOnlyList<Enchantment> Multiplicative { get; init; }

        /// <summary>
        /// The spells that add to a value.
        /// </summary>
        public IReadOnlyList<Enchantment> Additive { get; init; }

        public IReadOnlyList<Enchantment> Cooldowns { get; init; }

        /// <summary>
        /// The penalty for having died.
        /// </summary>
        public Enchantment? Vitae { get; init; }

        public void Write(ref MessageWriter writer)
        {
            EnchantmentMask flags = 0;

            if (Multiplicative != null)
                flags |= EnchantmentMask.Multiplicative;

            if (Additive != null)
                flags |= EnchantmentMask.Additive;

            if (Cooldowns != null)
                flags |= EnchantmentMask.Cooldown;

            if (Vitae != null)
                flags |= EnchantmentMask.Vitae;

            writer.WriteUInt32((uint)flags);

            if (Multiplicative != null)
                writer.WriteList(Multiplicative);

            if (Additive != null)
                writer.WriteList(Additive);

            if (Cooldowns != null)
                writer.WriteList(Cooldowns);

            if (Vitae != null)
                Vitae.GetValueOrDefault().Write(ref writer);
        }

        public static EnchantmentRegistry Read(ref MessageReader reader)
        {
            var flags = (EnchantmentMask)reader.ReadUInt32();

            // The order is the client's, and is not the order of the flags
            IReadOnlyList<Enchantment> multiplicative = (flags & EnchantmentMask.Multiplicative) != 0 ? reader.ReadList<Enchantment>() : null;
            IReadOnlyList<Enchantment> additive = (flags & EnchantmentMask.Additive) != 0 ? reader.ReadList<Enchantment>() : null;
            IReadOnlyList<Enchantment> cooldowns = (flags & EnchantmentMask.Cooldown) != 0 ? reader.ReadList<Enchantment>() : null;
            Enchantment? vitae = (flags & EnchantmentMask.Vitae) != 0 ? Enchantment.Read(ref reader) : null;

            return new EnchantmentRegistry { Multiplicative = multiplicative, Additive = additive, Cooldowns = cooldowns, Vitae = vitae };
        }
    }
}
