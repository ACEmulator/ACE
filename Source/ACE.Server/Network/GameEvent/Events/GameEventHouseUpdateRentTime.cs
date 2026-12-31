using System;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventUpdateRentTime;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventHouseUpdateRentTime : GameEventMessage
    {
        public GameEventHouseUpdateRentTime(Session session)
            : base(GameEventType.UpdateRentTime, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(0u)))
        {
            // when the current maintenance period began (unix timestamp)
        }
    }
}
