namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// A spell is added to the player's spellbook.
    /// </summary>
    /// <param name="Layer">Which casting of the spell, when it is on the player more than once.</param>
    public readonly record struct GameEventMagicUpdateSpell(ushort SpellId, ushort Layer) : IGameEvent<GameEventMagicUpdateSpell>
    {
        public static GameEventType EventType => GameEventType.MagicUpdateSpell;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt16(SpellId);
            writer.WriteUInt16(Layer);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventMagicUpdateSpell message)
        {
            var spellId = reader.ReadUInt16();
            var layer = reader.ReadUInt16();

            message = new GameEventMagicUpdateSpell(spellId, layer);

            return !reader.Failed;
        }
    }
}
