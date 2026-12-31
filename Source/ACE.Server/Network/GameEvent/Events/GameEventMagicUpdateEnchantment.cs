using ACE.Server.Network.Structure;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventMagicUpdateEnchantment;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// Apply an enchantment to your character.
    /// </summary>
    public class GameEventMagicUpdateEnchantment : GameEventMessage
    {
        public GameEventMagicUpdateEnchantment(Session session, Enchantment enchantment)
            : base(GameEventType.MagicUpdateEnchantment, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(enchantment.ToDefinition())))
        {
        }
    }
}
