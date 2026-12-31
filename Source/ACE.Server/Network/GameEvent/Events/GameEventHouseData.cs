using ACE.Server.Network.Structure;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventHouseData;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// House panel information for owners
    /// </summary>
    public class GameEventHouseData : GameEventMessage
    {
        public GameEventHouseData(Session session, HouseData data)
            : base(GameEventType.HouseData, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(data.ToDefinition())))
        {
        }
    }
}
