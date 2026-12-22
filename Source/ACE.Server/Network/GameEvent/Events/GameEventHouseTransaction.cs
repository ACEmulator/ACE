using System;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventHouseTransaction;

namespace ACE.Server.Network.GameEvent.Events
{
    /// <summary>
    /// House status?
    /// </summary>
    public class GameEventHouseTransaction : GameEventMessage
    {
        public GameEventHouseTransaction(Session session)
            : base(GameEventType.HouseTransaction, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(2u)))
        {
            // type of message to display
        }
    }
}
