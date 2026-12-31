using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventUpdateRentPayment;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventHouseUpdateRentPayment : GameEventMessage
    {
        public GameEventHouseUpdateRentPayment(Session session)
            : base(GameEventType.UpdateRentPayment, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(null)))
        {
        }
    }
}
