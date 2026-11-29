using System.Collections.Generic;

using ACE.Entity.Models;
using ACE.Networking.Common;
using ACE.Networking.Common.GameEvent;
using ACE.Server.Network.Structure;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// Silently remove multiple enchantments from your character (no message in the chat window).
    /// </summary>
    public class GameEventMagicDispelMultipleEnchantments : GameEventMessage
    {
        public GameEventMagicDispelMultipleEnchantments(Session session, List<LayeredSpell> spells)
            : base(GameEventType.MagicDispelMultipleEnchantments, GameMessageGroup.UIQueue, session, 204) // 204 is the max seen in retail pcaps
        {
            Writer.Write(spells);
        }

        public GameEventMagicDispelMultipleEnchantments(Session session, List<PropertiesEnchantmentRegistry> enchantments)
            : base(GameEventType.MagicDispelMultipleEnchantments, GameMessageGroup.UIQueue, session, 204) // 204 is the max seen in retail pcaps
        {
            Writer.Write(enchantments);
        }
    }
}
