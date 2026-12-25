using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventWieldObject;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventWieldItem : GameEventMessage
    {
        public GameEventWieldItem(Session session, uint objectId, EquipMask newLocation)
            : base(GameEventType.WieldObject, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(objectId, newLocation)))
        {
        }
    }
}
