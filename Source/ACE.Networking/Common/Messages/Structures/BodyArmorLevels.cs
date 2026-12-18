namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// The armor level of each part of a creature's body.
    /// </summary>
    public readonly record struct BodyArmorLevels(
        uint Head,
        uint Chest,
        uint Abdomen,
        uint UpperArm,
        uint LowerArm,
        uint Hand,
        uint UpperLeg,
        uint LowerLeg,
        uint Foot) : IMessageStructure<BodyArmorLevels>
    {
        public static int MinSize => 36;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Head);
            writer.WriteUInt32(Chest);
            writer.WriteUInt32(Abdomen);
            writer.WriteUInt32(UpperArm);
            writer.WriteUInt32(LowerArm);
            writer.WriteUInt32(Hand);
            writer.WriteUInt32(UpperLeg);
            writer.WriteUInt32(LowerLeg);
            writer.WriteUInt32(Foot);
        }

        public static BodyArmorLevels Read(ref MessageReader reader)
        {
            var head = reader.ReadUInt32();
            var chest = reader.ReadUInt32();
            var abdomen = reader.ReadUInt32();
            var upperArm = reader.ReadUInt32();
            var lowerArm = reader.ReadUInt32();
            var hand = reader.ReadUInt32();
            var upperLeg = reader.ReadUInt32();
            var lowerLeg = reader.ReadUInt32();
            var foot = reader.ReadUInt32();

            return new BodyArmorLevels(head, chest, abdomen, upperArm, lowerArm, hand, upperLeg, lowerLeg, foot);
        }
    }
}
