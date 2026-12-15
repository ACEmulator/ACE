namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// An enchantment on the player has ended.
    /// </summary>
    /// <param name="Layer">Which casting of the spell, when it is on the player more than once.</param>
    public readonly record struct GameEventMagicRemoveEnchantment(ushort SpellId, ushort Layer) : IGameEvent<GameEventMagicRemoveEnchantment>
    {
        public static GameEventType EventType => GameEventType.MagicRemoveEnchantment;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt16(SpellId);
            writer.WriteUInt16(Layer);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventMagicRemoveEnchantment message)
        {
            var spellId = reader.ReadUInt16();
            var layer = reader.ReadUInt16();

            message = new GameEventMagicRemoveEnchantment(spellId, layer);

            return !reader.Failed;
        }
    }
}
