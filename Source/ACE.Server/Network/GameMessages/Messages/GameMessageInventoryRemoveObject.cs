
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageInventoryRemoveObject;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageInventoryRemoveObject : GameMessage
    {
        public GameMessageInventoryRemoveObject(WorldObject worldObject)
            : base(GameMessageOpcode.InventoryRemoveObject, GameMessageGroup.UIQueue, BuildMessage(new Definition(worldObject.Guid.Full)))
        {
        }
    }
}
