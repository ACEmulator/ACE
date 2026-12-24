namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// The health of a creature, and its attributes when the appraisal went well enough to learn them.<para />
    /// retail: CreatureAppraisalProfile::Pack, CreatureAppraisalProfile::UnPack
    /// </summary>
    /// <param name="Attributes">Null when they are not learned, and then they are not sent.</param>
    /// <param name="Highlight">Null when no enchantment has changed an attribute, and then it is not sent.</param>
    public readonly record struct CreatureProfile(uint Health, uint MaxHealth, CreatureAttributes? Attributes, AttributeHighlight? Highlight)
        : IMessageStructure<CreatureProfile>
    {
        private const uint HasHighlight = 0x1;
        private const uint HasAttributes = 0x8;

        public static int MinSize => 12;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((Highlight != null ? HasHighlight : 0) | (Attributes != null ? HasAttributes : 0));
            writer.WriteUInt32(Health);
            writer.WriteUInt32(MaxHealth);

            if (Attributes != null)
                Attributes.GetValueOrDefault().Write(ref writer);

            if (Highlight != null)
                Highlight.GetValueOrDefault().Write(ref writer);
        }

        public static CreatureProfile Read(ref MessageReader reader)
        {
            var flags = reader.ReadUInt32();
            var health = reader.ReadUInt32();
            var maxHealth = reader.ReadUInt32();

            CreatureAttributes? attributes = (flags & HasAttributes) != 0 ? CreatureAttributes.Read(ref reader) : null;
            AttributeHighlight? highlight = (flags & HasHighlight) != 0 ? AttributeHighlight.Read(ref reader) : null;

            return new CreatureProfile(health, maxHealth, attributes, highlight);
        }
    }
}
