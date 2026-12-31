using System.Collections.Generic;

using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventAvailableHouses;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// Displays a list of available houses
    /// </summary>
    public class GameEventHouseAvailableHouses : GameEventMessage
    {
        public GameEventHouseAvailableHouses(Session session, HouseType type, List<uint> locations, int totalAvailable)
            : base(GameEventType.AvailableHouses, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(type, locations, totalAvailable)))
        {
        }
    }
}
