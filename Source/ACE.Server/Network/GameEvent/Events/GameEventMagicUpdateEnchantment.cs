using ACE.Networking.Common;
using ACE.Networking.Common.GameEvent;
using ACE.Server.Network.Structure;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// Apply an enchantment to your character.
    /// </summary>
    public class GameEventMagicUpdateEnchantment : GameEventMessage
    {
        public GameEventMagicUpdateEnchantment(Session session, Enchantment enchantment)
            : base(GameEventType.MagicUpdateEnchantment, GameMessageGroup.UIQueue, session, 68)
        {
            Writer.Write(enchantment);
        }
    }
}
