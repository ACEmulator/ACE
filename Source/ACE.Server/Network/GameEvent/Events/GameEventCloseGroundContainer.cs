
using ACE.Entity.Enum;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventCloseGroundContainer;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventCloseGroundContainer : GameEventMessage
    {
        public GameEventCloseGroundContainer(Session session, Container container)
            : base(GameEventType.CloseGroundContainer, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(container.Guid.Full)))
        {
        }
    }
}
