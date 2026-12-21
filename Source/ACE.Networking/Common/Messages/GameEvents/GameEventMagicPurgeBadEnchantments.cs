namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// Every harmful enchantment on the player has ended.
    /// </summary>
    public readonly record struct GameEventMagicPurgeBadEnchantments : IGameEvent<GameEventMagicPurgeBadEnchantments>
    {
        public static GameEventType EventType => GameEventType.MagicPurgeBadEnchantments;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameEventMagicPurgeBadEnchantments message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
