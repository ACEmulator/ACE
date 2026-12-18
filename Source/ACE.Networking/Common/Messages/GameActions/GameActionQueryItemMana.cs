namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks how much mana an item has.
    /// </summary>
    public readonly record struct GameActionQueryItemMana(uint ObjectId) : IGameAction<GameActionQueryItemMana>
    {
        public static GameActionType ActionType => GameActionType.QueryItemMana;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionQueryItemMana message)
        {
            var objectId = reader.ReadUInt32();

            message = new GameActionQueryItemMana(objectId);

            return !reader.Failed;
        }
    }
}
