namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Casts a spell that has no target.
    /// </summary>
    public readonly record struct GameActionCastUntargetedSpell(uint SpellId) : IGameAction<GameActionCastUntargetedSpell>
    {
        public static GameActionType ActionType => GameActionType.CastUntargetedSpell;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(SpellId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionCastUntargetedSpell message)
        {
            var spellId = reader.ReadUInt32();

            message = new GameActionCastUntargetedSpell(spellId);

            return !reader.Failed;
        }
    }
}
