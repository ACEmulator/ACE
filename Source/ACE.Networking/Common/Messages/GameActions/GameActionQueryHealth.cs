namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks how much health an object has.
    /// </summary>
    public readonly record struct GameActionQueryHealth(uint ObjectId) : IGameAction<GameActionQueryHealth>
    {
        public static GameActionType ActionType => GameActionType.QueryHealth;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionQueryHealth message)
        {
            var objectId = reader.ReadUInt32();

            message = new GameActionQueryHealth(objectId);

            return !reader.Failed;
        }
    }
}
