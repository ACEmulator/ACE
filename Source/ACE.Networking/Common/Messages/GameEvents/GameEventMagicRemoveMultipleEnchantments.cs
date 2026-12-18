using System.Collections.Generic;

using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// Several of the enchantments of the player's character have ended.
    /// </summary>
    public readonly record struct GameEventMagicRemoveMultipleEnchantments(
        IReadOnlyList<LayeredSpell> Enchantments) : IGameEvent<GameEventMagicRemoveMultipleEnchantments>
    {
        public static GameEventType EventType => GameEventType.MagicRemoveMultipleEnchantments;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteList(Enchantments);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventMagicRemoveMultipleEnchantments message)
        {
            var enchantments = reader.ReadList<LayeredSpell>();

            message = new GameEventMagicRemoveMultipleEnchantments(enchantments);

            return !reader.Failed;
        }
    }
}
