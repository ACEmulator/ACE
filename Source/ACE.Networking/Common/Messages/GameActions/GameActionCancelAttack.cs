namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Stops attacking.
    /// </summary>
    public readonly record struct GameActionCancelAttack : IGameAction<GameActionCancelAttack>
    {
        public static GameActionType ActionType => GameActionType.CancelAttack;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionCancelAttack message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
