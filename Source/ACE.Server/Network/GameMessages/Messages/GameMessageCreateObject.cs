using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageObjectCreate;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageCreateObject : GameMessage
    {
        public GameMessageCreateObject(WorldObject worldObject, bool adminvision = false, bool adminnodraw = false)
            : base(GameMessageOpcode.ObjectCreate, GameMessageGroup.SmartboxQueue, BuildMessage(new Definition(
                worldObject.Guid.Full,
                worldObject.DescribeAppearance(),       // first: it can change the icon that the last one has
                worldObject.DescribePhysics(adminvision, adminnodraw),
                worldObject.DescribeWeenie(adminvision))))
        {
        }
    }
}
