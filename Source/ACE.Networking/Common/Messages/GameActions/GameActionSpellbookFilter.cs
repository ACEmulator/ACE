using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Sets which spells the spellbook shows.
    /// </summary>
    public readonly record struct GameActionSpellbookFilter(SpellBookFilterOptions Filters) : IGameAction<GameActionSpellbookFilter>
    {
        public static GameActionType ActionType => GameActionType.SpellbookFilter;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Filters);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionSpellbookFilter message)
        {
            var filters = (SpellBookFilterOptions)reader.ReadUInt32();

            message = new GameActionSpellbookFilter(filters);

            return !reader.Failed;
        }
    }
}
