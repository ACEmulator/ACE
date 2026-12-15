using System.Collections.Generic;

using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// Several enchantments have been put on the player's character.
    /// </summary>
    public readonly record struct GameEventMagicUpdateMultipleEnchantments(IReadOnlyList<Enchantment> Enchantments) : IGameEvent<GameEventMagicUpdateMultipleEnchantments>
    {
        public static GameEventType EventType => GameEventType.MagicUpdateMultipleEnchantments;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteList(Enchantments);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventMagicUpdateMultipleEnchantments message)
        {
            var enchantments = reader.ReadList<Enchantment>();

            message = new GameEventMagicUpdateMultipleEnchantments(enchantments);

            return !reader.Failed;
        }
    }
}
