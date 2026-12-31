using System.Linq;

using ACE.Entity.Enum;
using ACE.Networking.Common.Messages.Structures;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventViewContents;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventViewContents : GameEventMessage
    {
        public GameEventViewContents(Session session, Container container)
            : base(GameEventType.ViewContents, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(
                container.Guid.Full,
                container.Inventory.Values.OrderBy(x => x.PlacementPosition).Select(x => new ContentProfile(x.Guid.Full, GetContainerType(x))).ToList())))
        {
        }

        private static ContainerType GetContainerType(WorldObject item)
        {
            if (item.WeenieType == WeenieType.Container)
                return ContainerType.Container;

            return item.RequiresPackSlot ? ContainerType.Foci : ContainerType.NonContainer;
        }
    }
}
