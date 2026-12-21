using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// An enchantment has been put on the player's character, or one that it has is renewed.
    /// </summary>
    public readonly record struct GameEventMagicUpdateEnchantment(Enchantment Enchantment) : IGameEvent<GameEventMagicUpdateEnchantment>
    {
        public static GameEventType EventType => GameEventType.MagicUpdateEnchantment;

        public void Write(ref MessageWriter writer)
        {
            Enchantment.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventMagicUpdateEnchantment message)
        {
            var enchantment = Enchantment.Read(ref reader);

            message = new GameEventMagicUpdateEnchantment(enchantment);

            return !reader.Failed;
        }
    }
}
