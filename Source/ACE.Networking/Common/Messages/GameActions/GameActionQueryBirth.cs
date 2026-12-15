namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks for a character's date of birth.
    /// </summary>
    public readonly record struct GameActionQueryBirth(uint ObjectId) : IGameAction<GameActionQueryBirth>
    {
        public static GameActionType ActionType => GameActionType.QueryBirth;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionQueryBirth message)
        {
            var objectId = reader.ReadUInt32();

            message = new GameActionQueryBirth(objectId);

            return !reader.Failed;
        }
    }
}
