namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks for a character's age.
    /// </summary>
    public readonly record struct GameActionQueryAge(uint ObjectId) : IGameAction<GameActionQueryAge>
    {
        public static GameActionType ActionType => GameActionType.QueryAge;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionQueryAge message)
        {
            var objectId = reader.ReadUInt32();

            message = new GameActionQueryAge(objectId);

            return !reader.Failed;
        }
    }
}
