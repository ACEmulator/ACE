namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Names a level of officers of the allegiance.
    /// </summary>
    public readonly record struct GameActionSetAllegianceOfficerTitle(uint Level, string Title) : IGameAction<GameActionSetAllegianceOfficerTitle>
    {
        public static GameActionType ActionType => GameActionType.SetAllegianceOfficerTitle;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Level);
            writer.WriteString16(Title);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionSetAllegianceOfficerTitle message)
        {
            var level = reader.ReadUInt32();
            var title = reader.ReadString16();

            message = new GameActionSetAllegianceOfficerTitle(level, title);

            return !reader.Failed;
        }
    }
}
