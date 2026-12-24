namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// An enchantment on the player was dispelled.
    /// </summary>
    /// <param name="Layer">Which casting of the spell, when it is on the player more than once.</param>
    public readonly record struct GameEventMagicDispelEnchantment(ushort SpellId, ushort Layer) : IGameEvent<GameEventMagicDispelEnchantment>
    {
        public static GameEventType EventType => GameEventType.MagicDispelEnchantment;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt16(SpellId);
            writer.WriteUInt16(Layer);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventMagicDispelEnchantment message)
        {
            var spellId = reader.ReadUInt16();
            var layer = reader.ReadUInt16();

            message = new GameEventMagicDispelEnchantment(spellId, layer);

            return !reader.Failed;
        }
    }
}
