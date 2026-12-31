using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventMagicPurgeEnchantments;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// Silently remove all enchantments from your character, e.g. when you die (no message in the chat window).
    /// </summary>
    public class GameEventMagicPurgeEnchantments : GameEventMessage
    {
        public GameEventMagicPurgeEnchantments(Session session)
            : base(GameEventType.MagicPurgeEnchantments, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition()))
        {
            // nothing else to send here
        }
    }
}
