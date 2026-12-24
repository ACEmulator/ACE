namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// The looks that a player chose for a new character: each a place in the lists that the dat files have for the heritage and the gender.<para />
    /// retail: ACCharGenResult::CG_Pack
    /// </summary>
    /// <param name="SkinShade">From 0 to 1, as are the other shades.</param>
    public readonly record struct CharacterAppearance(
        uint Eyes,
        uint Nose,
        uint Mouth,
        uint HairColor,
        uint EyeColor,
        uint HairStyle,
        uint HeadgearStyle,
        uint HeadgearColor,
        uint ShirtStyle,
        uint ShirtColor,
        uint TrousersStyle,
        uint TrousersColor,
        uint FootwearStyle,
        uint FootwearColor,
        double SkinShade,
        double HairShade,
        double HeadgearShade,
        double ShirtShade,
        double TrousersShade,
        double FootwearShade) : IMessageStructure<CharacterAppearance>
    {
        public static int MinSize => 104;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Eyes);
            writer.WriteUInt32(Nose);
            writer.WriteUInt32(Mouth);
            writer.WriteUInt32(HairColor);
            writer.WriteUInt32(EyeColor);
            writer.WriteUInt32(HairStyle);
            writer.WriteUInt32(HeadgearStyle);
            writer.WriteUInt32(HeadgearColor);
            writer.WriteUInt32(ShirtStyle);
            writer.WriteUInt32(ShirtColor);
            writer.WriteUInt32(TrousersStyle);
            writer.WriteUInt32(TrousersColor);
            writer.WriteUInt32(FootwearStyle);
            writer.WriteUInt32(FootwearColor);
            writer.WriteDouble(SkinShade);
            writer.WriteDouble(HairShade);
            writer.WriteDouble(HeadgearShade);
            writer.WriteDouble(ShirtShade);
            writer.WriteDouble(TrousersShade);
            writer.WriteDouble(FootwearShade);
        }

        public static CharacterAppearance Read(ref MessageReader reader)
        {
            var eyes = reader.ReadUInt32();
            var nose = reader.ReadUInt32();
            var mouth = reader.ReadUInt32();
            var hairColor = reader.ReadUInt32();
            var eyeColor = reader.ReadUInt32();
            var hairStyle = reader.ReadUInt32();
            var headgearStyle = reader.ReadUInt32();
            var headgearColor = reader.ReadUInt32();
            var shirtStyle = reader.ReadUInt32();
            var shirtColor = reader.ReadUInt32();
            var trousersStyle = reader.ReadUInt32();
            var trousersColor = reader.ReadUInt32();
            var footwearStyle = reader.ReadUInt32();
            var footwearColor = reader.ReadUInt32();
            var skinShade = reader.ReadDouble();
            var hairShade = reader.ReadDouble();
            var headgearShade = reader.ReadDouble();
            var shirtShade = reader.ReadDouble();
            var trousersShade = reader.ReadDouble();
            var footwearShade = reader.ReadDouble();

            return new CharacterAppearance(eyes, nose, mouth, hairColor, eyeColor, hairStyle, headgearStyle, headgearColor, shirtStyle, shirtColor, trousersStyle, trousersColor, footwearStyle, footwearColor, skinShade, hairShade, headgearShade, shirtShade, trousersShade, footwearShade);
        }
    }
}
