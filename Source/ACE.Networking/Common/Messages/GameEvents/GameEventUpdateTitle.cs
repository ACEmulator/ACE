namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The player has a new title.
    /// </summary>
    public readonly record struct GameEventUpdateTitle(uint TitleId, bool SetAsDisplayTitle) : IGameEvent<GameEventUpdateTitle>
    {
        public static GameEventType EventType => GameEventType.UpdateTitle;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(TitleId);
            writer.WriteUInt32((uint)(SetAsDisplayTitle ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameEventUpdateTitle message)
        {
            var titleId = reader.ReadUInt32();
            var setAsDisplayTitle = reader.ReadUInt32() != 0;

            message = new GameEventUpdateTitle(titleId, setAsDisplayTitle);

            return !reader.Failed;
        }
    }
}
