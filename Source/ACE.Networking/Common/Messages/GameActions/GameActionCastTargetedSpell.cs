namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Casts a spell at something.
    /// </summary>
    public readonly record struct GameActionCastTargetedSpell(uint TargetId, uint SpellId) : IGameAction<GameActionCastTargetedSpell>
    {
        public static GameActionType ActionType => GameActionType.CastTargetedSpell;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(TargetId);
            writer.WriteUInt32(SpellId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionCastTargetedSpell message)
        {
            var targetId = reader.ReadUInt32();
            var spellId = reader.ReadUInt32();

            message = new GameActionCastTargetedSpell(targetId, spellId);

            return !reader.Failed;
        }
    }
}
