namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// A spell is taken out of the player's spellbook.
    /// </summary>
    /// <param name="Layer">Which casting of the spell, when it is on the player more than once.</param>
    public readonly record struct GameEventMagicRemoveSpell(ushort SpellId, ushort Layer) : IGameEvent<GameEventMagicRemoveSpell>
    {
        public static GameEventType EventType => GameEventType.MagicRemoveSpell;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt16(SpellId);
            writer.WriteUInt16(Layer);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventMagicRemoveSpell message)
        {
            var spellId = reader.ReadUInt16();
            var layer = reader.ReadUInt16();

            message = new GameEventMagicRemoveSpell(spellId, layer);

            return !reader.Failed;
        }
    }
}
