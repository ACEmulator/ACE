namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// An advocate teleports a character.
    /// </summary>
    public readonly record struct GameActionAdvocateTeleport(string Target) : IGameAction<GameActionAdvocateTeleport>
    {
        public static GameActionType ActionType => GameActionType.AdvocateTeleport;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Target);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAdvocateTeleport message)
        {
            var target = reader.ReadString16();

            message = new GameActionAdvocateTeleport(target);

            return !reader.Failed;
        }
    }
}
