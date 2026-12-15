using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Locks or unlocks the allegiance, or asks about its lock.
    /// </summary>
    public readonly record struct GameActionDoAllegianceLockAction(AllegianceLockAction Action) : IGameAction<GameActionDoAllegianceLockAction>
    {
        public static GameActionType ActionType => GameActionType.DoAllegianceLockAction;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Action);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionDoAllegianceLockAction message)
        {
            var action = (AllegianceLockAction)reader.ReadUInt32();

            message = new GameActionDoAllegianceLockAction(action);

            return !reader.Failed;
        }
    }
}
