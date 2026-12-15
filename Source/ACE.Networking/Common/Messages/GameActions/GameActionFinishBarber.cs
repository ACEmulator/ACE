namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Changes the looks of the player's character, at a barber.
    /// </summary>
    /// <param name="Option1">For an Empyrean, whether it stands on the ground and doesn't float.</param>
    public readonly record struct GameActionFinishBarber(
        uint BasePaletteId,
        uint HeadObjectId,
        uint HairTextureId,
        uint DefaultHairTextureId,
        uint EyesTextureId,
        uint DefaultEyesTextureId,
        uint NoseTextureId,
        uint DefaultNoseTextureId,
        uint MouthTextureId,
        uint DefaultMouthTextureId,
        uint SkinPaletteId,
        uint HairPaletteId,
        uint EyesPaletteId,
        uint SetupId,
        uint Option1,
        uint Option2) : IGameAction<GameActionFinishBarber>
    {
        public static GameActionType ActionType => GameActionType.FinishBarber;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BasePaletteId);
            writer.WriteUInt32(HeadObjectId);
            writer.WriteUInt32(HairTextureId);
            writer.WriteUInt32(DefaultHairTextureId);
            writer.WriteUInt32(EyesTextureId);
            writer.WriteUInt32(DefaultEyesTextureId);
            writer.WriteUInt32(NoseTextureId);
            writer.WriteUInt32(DefaultNoseTextureId);
            writer.WriteUInt32(MouthTextureId);
            writer.WriteUInt32(DefaultMouthTextureId);
            writer.WriteUInt32(SkinPaletteId);
            writer.WriteUInt32(HairPaletteId);
            writer.WriteUInt32(EyesPaletteId);
            writer.WriteUInt32(SetupId);
            writer.WriteUInt32(Option1);
            writer.WriteUInt32(Option2);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionFinishBarber message)
        {
            var basePaletteId = reader.ReadUInt32();
            var headObjectId = reader.ReadUInt32();
            var hairTextureId = reader.ReadUInt32();
            var defaultHairTextureId = reader.ReadUInt32();
            var eyesTextureId = reader.ReadUInt32();
            var defaultEyesTextureId = reader.ReadUInt32();
            var noseTextureId = reader.ReadUInt32();
            var defaultNoseTextureId = reader.ReadUInt32();
            var mouthTextureId = reader.ReadUInt32();
            var defaultMouthTextureId = reader.ReadUInt32();
            var skinPaletteId = reader.ReadUInt32();
            var hairPaletteId = reader.ReadUInt32();
            var eyesPaletteId = reader.ReadUInt32();
            var setupId = reader.ReadUInt32();
            var option1 = reader.ReadUInt32();
            var option2 = reader.ReadUInt32();

            message = new GameActionFinishBarber(basePaletteId, headObjectId, hairTextureId, defaultHairTextureId, eyesTextureId, defaultEyesTextureId, noseTextureId, defaultNoseTextureId, mouthTextureId, defaultMouthTextureId, skinPaletteId, hairPaletteId, eyesPaletteId, setupId, option1, option2);

            return !reader.Failed;
        }
    }
}
