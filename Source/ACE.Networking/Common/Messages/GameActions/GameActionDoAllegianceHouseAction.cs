using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Does something with the allegiance's mansion.
    /// </summary>
    public readonly record struct GameActionDoAllegianceHouseAction(AllegianceHouseAction Action) : IGameAction<GameActionDoAllegianceHouseAction>
    {
        public static GameActionType ActionType => GameActionType.DoAllegianceHouseAction;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Action);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionDoAllegianceHouseAction message)
        {
            var action = (AllegianceHouseAction)reader.ReadUInt32();

            message = new GameActionDoAllegianceHouseAction(action);

            return !reader.Failed;
        }
    }
}
