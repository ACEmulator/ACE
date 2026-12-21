namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The answer to the player's question about an item's mana.
    /// </summary>
    /// <param name="Mana">The mana as a part of the most that the item holds, from 0 to 1.</param>
    public readonly record struct GameEventQueryItemManaResponse(uint ObjectId, float Mana, bool Success) : IGameEvent<GameEventQueryItemManaResponse>
    {
        public static GameEventType EventType => GameEventType.QueryItemManaResponse;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteSingle(Mana);
            writer.WriteUInt32((uint)(Success ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameEventQueryItemManaResponse message)
        {
            var objectId = reader.ReadUInt32();
            var mana = reader.ReadSingle();
            var success = reader.ReadUInt32() != 0;

            message = new GameEventQueryItemManaResponse(objectId, mana, success);

            return !reader.Failed;
        }
    }
}
