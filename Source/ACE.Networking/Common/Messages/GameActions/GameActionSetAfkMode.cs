namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Goes away from the keyboard, or comes back.
    /// </summary>
    public readonly record struct GameActionSetAfkMode(bool Afk) : IGameAction<GameActionSetAfkMode>
    {
        public static GameActionType ActionType => GameActionType.SetAfkMode;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)(Afk ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameActionSetAfkMode message)
        {
            var afk = reader.ReadUInt32() != 0;

            message = new GameActionSetAfkMode(afk);

            return !reader.Failed;
        }
    }
}
