namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// How much health an object has, as the answer to the player's question.
    /// </summary>
    /// <param name="Health">As a part of its most, from 0 to 1.</param>
    public readonly record struct GameEventUpdateHealth(uint ObjectId, float Health) : IGameEvent<GameEventUpdateHealth>
    {
        public static GameEventType EventType => GameEventType.UpdateHealth;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteSingle(Health);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventUpdateHealth message)
        {
            var objectId = reader.ReadUInt32();
            var health = reader.ReadSingle();

            message = new GameEventUpdateHealth(objectId, health);

            return !reader.Failed;
        }
    }
}
