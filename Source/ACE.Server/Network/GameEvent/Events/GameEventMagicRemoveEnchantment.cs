using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventMagicRemoveEnchantment;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// Remove an enchantment from your character.
    /// </summary>
    public class GameEventMagicRemoveEnchantment : GameEventMessage
    {
        public GameEventMagicRemoveEnchantment(Session session, ushort spellID, ushort layer)
            : base(GameEventType.MagicRemoveEnchantment, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(spellID, layer)))
        {
        }
    }
}
