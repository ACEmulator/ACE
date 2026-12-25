using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventMagicUpdateSpell;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// Adds a spell to the player's spellbook.
    /// </summary>
    public class GameEventMagicUpdateSpell : GameEventMessage
    {
        public GameEventMagicUpdateSpell(Session session, ushort spellId, ushort layer = 0)
            : base(GameEventType.MagicUpdateSpell, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(spellId, layer)))
        {
            // layer: unused?
        }
    }
}
