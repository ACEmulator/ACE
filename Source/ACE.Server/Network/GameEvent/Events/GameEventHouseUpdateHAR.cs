using ACE.Server.Network.Structure;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventUpdateHAR;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// Update house access records, aka guest list
    /// </summary>
    public class GameEventUpdateHAR : GameEventMessage
    {
        public GameEventUpdateHAR(Session session, House house)
            : base(GameEventType.UpdateHAR, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(new HouseAccess(house).ToDefinition())))
        {
        }
    }
}
