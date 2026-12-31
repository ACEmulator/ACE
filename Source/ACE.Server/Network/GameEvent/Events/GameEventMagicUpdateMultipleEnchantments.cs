using System.Collections.Generic;

using ACE.Server.Network.Structure;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventMagicUpdateMultipleEnchantments;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// Updates multiple enchantments for your character.
    /// </summary>
    public class GameEventMagicUpdateMultipleEnchantments : GameEventMessage
    {
        public GameEventMagicUpdateMultipleEnchantments(Session session, List<Enchantment> enchantments)
            : base(GameEventType.MagicUpdateMultipleEnchantments, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(enchantments.ConvertAll(e => e.ToDefinition()))))
        {
        }
    }
}
