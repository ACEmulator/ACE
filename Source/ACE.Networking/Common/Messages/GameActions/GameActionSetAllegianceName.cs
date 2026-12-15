namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Names the allegiance.
    /// </summary>
    public readonly record struct GameActionSetAllegianceName(string Name) : IGameAction<GameActionSetAllegianceName>
    {
        public static GameActionType ActionType => GameActionType.SetAllegianceName;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Name);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionSetAllegianceName message)
        {
            var name = reader.ReadString16();

            message = new GameActionSetAllegianceName(name);

            return !reader.Failed;
        }
    }
}
