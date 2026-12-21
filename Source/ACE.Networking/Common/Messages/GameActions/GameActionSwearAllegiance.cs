namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Swears allegiance to another player.
    /// </summary>
    public readonly record struct GameActionSwearAllegiance(uint TargetId) : IGameAction<GameActionSwearAllegiance>
    {
        public static GameActionType ActionType => GameActionType.SwearAllegiance;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(TargetId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionSwearAllegiance message)
        {
            var targetId = reader.ReadUInt32();

            message = new GameActionSwearAllegiance(targetId);

            return !reader.Failed;
        }
    }
}
