namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Starts a fellowship.
    /// </summary>
    public readonly record struct GameActionFellowshipCreate(string Name, bool ShareXp) : IGameAction<GameActionFellowshipCreate>
    {
        public static GameActionType ActionType => GameActionType.FellowshipCreate;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Name);
            writer.WriteUInt32((uint)(ShareXp ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameActionFellowshipCreate message)
        {
            var name = reader.ReadString16();
            var shareXp = reader.ReadUInt32() != 0;

            message = new GameActionFellowshipCreate(name, shareXp);

            return !reader.Failed;
        }
    }
}
