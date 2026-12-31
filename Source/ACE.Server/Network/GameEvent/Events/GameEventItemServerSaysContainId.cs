using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventInventoryPutObjInContainer;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventItemServerSaysContainId : GameEventMessage
    {
        public GameEventItemServerSaysContainId(Session session, WorldObject itemToBeContained, WorldObject container)
            : base(GameEventType.InventoryPutObjInContainer, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(
                itemToBeContained.Guid.Full,
                container.Guid.Full,
                (uint)(itemToBeContained.PlacementPosition ?? 0),
                itemToBeContained.ContainerType)))
        {
        }
    }
}
