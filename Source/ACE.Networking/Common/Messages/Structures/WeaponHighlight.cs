namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// Which of a weapon's values are changed by enchantments.
    /// </summary>
    /// <param name="Highlights">The values that an enchantment has changed, which the client shows in a color.</param>
    /// <param name="Colors">Of those, the ones that are changed for the better. The client shows them green and the others red.</param>
    public readonly record struct WeaponHighlight(WeaponMask Highlights, WeaponMask Colors) : IMessageStructure<WeaponHighlight>
    {
        public static int MinSize => 4;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt16((ushort)Highlights);
            writer.WriteUInt16((ushort)Colors);
        }

        public static WeaponHighlight Read(ref MessageReader reader)
        {
            var highlights = (WeaponMask)reader.ReadUInt16();
            var colors = (WeaponMask)reader.ReadUInt16();

            return new WeaponHighlight(highlights, colors);
        }
    }
}
