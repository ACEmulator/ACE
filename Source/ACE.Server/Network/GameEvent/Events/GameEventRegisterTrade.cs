using ACE.Entity;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventRegisterTrade;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventRegisterTrade : GameEventMessage
    {
        public GameEventRegisterTrade(Session session, ObjectGuid initiator, ObjectGuid partner)
            : base(GameEventType.RegisterTrade, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(initiator.Full, partner.Full, 0L)))
        {
        }
    }
}
