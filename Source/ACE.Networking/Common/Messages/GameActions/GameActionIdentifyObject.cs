namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Examines an object.
    /// </summary>
    public readonly record struct GameActionIdentifyObject(uint ObjectId) : IGameAction<GameActionIdentifyObject>
    {
        public static GameActionType ActionType => GameActionType.IdentifyObject;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionIdentifyObject message)
        {
            var objectId = reader.ReadUInt32();

            message = new GameActionIdentifyObject(objectId);

            return !reader.Failed;
        }
    }
}
