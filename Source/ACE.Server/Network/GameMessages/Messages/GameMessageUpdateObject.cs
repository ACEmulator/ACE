using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageUpdateObject;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageUpdateObject : GameMessage
    {
        public GameMessageUpdateObject(WorldObject worldObject, bool adminvision = false, bool changenodraw = false)
            : base(GameMessageOpcode.UpdateObject, GameMessageGroup.SmartboxQueue, BuildMessage(new Definition(
                worldObject.Guid.Full,
                worldObject.DescribeAppearance(),       // first: it can change the icon that the last one has
                worldObject.DescribePhysics(adminvision, changenodraw),
                worldObject.DescribeWeenie(adminvision))))
        {
        }
    }
}
