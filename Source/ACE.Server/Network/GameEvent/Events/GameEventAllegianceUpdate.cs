using ACE.Server.Entity;
using ACE.Server.Network.Structure;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventAllegianceUpdate;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventAllegianceUpdate : GameEventMessage
    {
        /// <summary>
        /// Returns info related to a player's monarch, patron, and vassals.
        /// </summary>
        public GameEventAllegianceUpdate(Session session, Allegiance allegiance, AllegianceNode node)
            : base(GameEventType.AllegianceUpdate, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(node?.Rank ?? 0, new AllegianceProfile(allegiance, node).ToDefinition())))
        {
        }
    }
}
