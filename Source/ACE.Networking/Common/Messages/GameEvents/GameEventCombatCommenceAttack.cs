namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The player's attack has begun.
    /// </summary>
    public readonly record struct GameEventCombatCommenceAttack : IGameEvent<GameEventCombatCommenceAttack>
    {
        public static GameEventType EventType => GameEventType.CombatCommenceAttack;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameEventCombatCommenceAttack message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
