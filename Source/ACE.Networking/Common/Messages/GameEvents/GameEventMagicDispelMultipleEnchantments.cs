using System.Collections.Generic;

using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// Several of the enchantments of the player's character have been dispelled.
    /// </summary>
    public readonly record struct GameEventMagicDispelMultipleEnchantments(
        IReadOnlyList<LayeredSpell> Enchantments) : IGameEvent<GameEventMagicDispelMultipleEnchantments>
    {
        public static GameEventType EventType => GameEventType.MagicDispelMultipleEnchantments;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteList(Enchantments);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventMagicDispelMultipleEnchantments message)
        {
            var enchantments = reader.ReadList<LayeredSpell>();

            message = new GameEventMagicDispelMultipleEnchantments(enchantments);

            return !reader.Failed;
        }
    }
}
