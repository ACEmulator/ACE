using System.Collections.Generic;

using ACE.Server.Network.Structure;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventMagicRemoveMultipleEnchantments;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// Removes multiple enchantments from your character.
    /// </summary>
    public class GameEventMagicRemoveMultipleEnchantments : GameEventMessage
    {
        public GameEventMagicRemoveMultipleEnchantments(Session session, List<LayeredSpell> spells)
            : base(GameEventType.MagicRemoveMultipleEnchantments, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(spells.ConvertAll(s => s.ToDefinition()))))
        {
        }
    }
}
