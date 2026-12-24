namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// Names one enchantment on an object: its spell, and the layer that tells apart the enchantments of the same spell.
    /// </summary>
    public readonly record struct LayeredSpell(ushort SpellId, ushort Layer) : IMessageStructure<LayeredSpell>
    {
        public static int MinSize => 4;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt16(SpellId);
            writer.WriteUInt16(Layer);
        }

        public static LayeredSpell Read(ref MessageReader reader)
        {
            var spellId = reader.ReadUInt16();
            var layer = reader.ReadUInt16();

            return new LayeredSpell(spellId, layer);
        }
    }
}
