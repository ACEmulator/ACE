namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A spell that a character or a creature knows.<para />
    /// retail: SpellBookPage::Pack, SpellBookPage::UnPack
    /// </summary>
    /// <param name="CastingLikelihood">How likely a creature is to cast the spell, from 0 to 1. It means nothing for a player's character.
    /// It is sent with 2 added to it, and so with fewer digits than it has here.</param>
    public readonly record struct SpellBookPage(uint SpellId, float CastingLikelihood) : ITableEntry<SpellBookPage>
    {
        // The likelihood is sent with this added to it. A number below it marks an older layout, which is refused.
        private const float Layout = 2f;

        public static int MinSize => 8;

        public uint Key => SpellId;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(SpellId);
            writer.WriteSingle(CastingLikelihood + Layout);
        }

        public static SpellBookPage Read(ref MessageReader reader)
        {
            var spellId = reader.ReadUInt32();
            var sent = reader.ReadSingle();

            // Also refuses a value that is not a number
            if (!(sent >= Layout))
                reader.Fail();

            return new SpellBookPage(spellId, sent - Layout);
        }
    }
}
