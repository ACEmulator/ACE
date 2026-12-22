using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventInventoryPutObjectIn3D;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventItemServerSaysMoveItem : GameEventMessage
    {
        public GameEventItemServerSaysMoveItem(Session session, WorldObject worldObject)
            : base(GameEventType.InventoryPutObjectIn3D, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(worldObject.Guid.Full)))
        {
        }
    }
}
