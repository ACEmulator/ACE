namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Takes a spell off one of the spell bars.
    /// </summary>
    /// <param name="SpellBar">Which bar, from 0.</param>
    public readonly record struct GameActionRemoveSpellFavorite(uint SpellId, uint SpellBar) : IGameAction<GameActionRemoveSpellFavorite>
    {
        public static GameActionType ActionType => GameActionType.RemoveSpellFavorite;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(SpellId);
            writer.WriteUInt32(SpellBar);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRemoveSpellFavorite message)
        {
            var spellId = reader.ReadUInt32();
            var spellBar = reader.ReadUInt32();

            message = new GameActionRemoveSpellFavorite(spellId, spellBar);

            return !reader.Failed;
        }
    }
}
