namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Takes a spell out of the player's spellbook.
    /// </summary>
    public readonly record struct GameActionRemoveSpellC2S(uint SpellId) : IGameAction<GameActionRemoveSpellC2S>
    {
        public static GameActionType ActionType => GameActionType.RemoveSpellC2S;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(SpellId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRemoveSpellC2S message)
        {
            var spellId = reader.ReadUInt32();

            message = new GameActionRemoveSpellC2S(spellId);

            return !reader.Failed;
        }
    }
}
