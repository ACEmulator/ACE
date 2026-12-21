namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Puts a spell on one of the spell bars.
    /// </summary>
    /// <param name="Position">The place on the bar, from 0.</param>
    /// <param name="SpellBar">Which bar, from 0.</param>
    public readonly record struct GameActionAddSpellFavorite(uint SpellId, uint Position, uint SpellBar) : IGameAction<GameActionAddSpellFavorite>
    {
        public static GameActionType ActionType => GameActionType.AddSpellFavorite;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(SpellId);
            writer.WriteUInt32(Position);
            writer.WriteUInt32(SpellBar);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAddSpellFavorite message)
        {
            var spellId = reader.ReadUInt32();
            var position = reader.ReadUInt32();
            var spellBar = reader.ReadUInt32();

            message = new GameActionAddSpellFavorite(spellId, position, spellBar);

            return !reader.Failed;
        }
    }
}
