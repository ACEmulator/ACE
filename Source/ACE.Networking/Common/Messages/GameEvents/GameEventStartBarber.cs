namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// Opens the barber's window with the character's looks as they are.
    /// </summary>
    /// <param name="Option1">1 for a character with the Empyrean motion table.</param>
    /// <param name="Option2">ACE sends 0.</param>
    public readonly record struct GameEventStartBarber(
        uint BasePalette,
        uint HeadObject,
        uint HairTexture,
        uint DefaultHairTexture,
        uint EyesTexture,
        uint DefaultEyesTexture,
        uint NoseTexture,
        uint DefaultNoseTexture,
        uint MouthTexture,
        uint DefaultMouthTexture,
        uint SkinPalette,
        uint HairPalette,
        uint EyesPalette,
        uint SetupId,
        int Option1,
        int Option2) : IGameEvent<GameEventStartBarber>
    {
        public static GameEventType EventType => GameEventType.StartBarber;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BasePalette);
            writer.WriteUInt32(HeadObject);
            writer.WriteUInt32(HairTexture);
            writer.WriteUInt32(DefaultHairTexture);
            writer.WriteUInt32(EyesTexture);
            writer.WriteUInt32(DefaultEyesTexture);
            writer.WriteUInt32(NoseTexture);
            writer.WriteUInt32(DefaultNoseTexture);
            writer.WriteUInt32(MouthTexture);
            writer.WriteUInt32(DefaultMouthTexture);
            writer.WriteUInt32(SkinPalette);
            writer.WriteUInt32(HairPalette);
            writer.WriteUInt32(EyesPalette);
            writer.WriteUInt32(SetupId);
            writer.WriteInt32(Option1);
            writer.WriteInt32(Option2);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventStartBarber message)
        {
            var basePalette = reader.ReadUInt32();
            var headObject = reader.ReadUInt32();
            var hairTexture = reader.ReadUInt32();
            var defaultHairTexture = reader.ReadUInt32();
            var eyesTexture = reader.ReadUInt32();
            var defaultEyesTexture = reader.ReadUInt32();
            var noseTexture = reader.ReadUInt32();
            var defaultNoseTexture = reader.ReadUInt32();
            var mouthTexture = reader.ReadUInt32();
            var defaultMouthTexture = reader.ReadUInt32();
            var skinPalette = reader.ReadUInt32();
            var hairPalette = reader.ReadUInt32();
            var eyesPalette = reader.ReadUInt32();
            var setupId = reader.ReadUInt32();
            var option1 = reader.ReadInt32();
            var option2 = reader.ReadInt32();

            message = new GameEventStartBarber(basePalette, headObject, hairTexture, defaultHairTexture, eyesTexture, defaultEyesTexture, noseTexture, defaultNoseTexture, mouthTexture, defaultMouthTexture, skinPalette, hairPalette, eyesPalette, setupId, option1, option2);

            return !reader.Failed;
        }
    }
}
