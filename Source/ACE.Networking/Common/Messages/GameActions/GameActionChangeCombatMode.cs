using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Goes into or out of a combat mode.
    /// </summary>
    public readonly record struct GameActionChangeCombatMode(CombatMode Mode) : IGameAction<GameActionChangeCombatMode>
    {
        public static GameActionType ActionType => GameActionType.ChangeCombatMode;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Mode);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionChangeCombatMode message)
        {
            var mode = (CombatMode)reader.ReadUInt32();

            message = new GameActionChangeCombatMode(mode);

            return !reader.Failed;
        }
    }
}
