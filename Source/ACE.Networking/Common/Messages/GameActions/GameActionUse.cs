namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Uses an object.
    /// </summary>
    public readonly record struct GameActionUse(uint ObjectId) : IGameAction<GameActionUse>
    {
        public static GameActionType ActionType => GameActionType.Use;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionUse message)
        {
            var objectId = reader.ReadUInt32();

            message = new GameActionUse(objectId);

            return !reader.Failed;
        }
    }
}
