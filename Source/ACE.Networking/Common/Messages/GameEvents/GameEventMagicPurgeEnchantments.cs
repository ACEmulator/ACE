namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// Every enchantment on the player has ended, as at death.
    /// </summary>
    public readonly record struct GameEventMagicPurgeEnchantments : IGameEvent<GameEventMagicPurgeEnchantments>
    {
        public static GameEventType EventType => GameEventType.MagicPurgeEnchantments;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameEventMagicPurgeEnchantments message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
