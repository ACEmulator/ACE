using ACE.Entity.Enum;
using System;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventHouseStatus;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventHouseStatus : GameEventMessage
    {
        public GameEventHouseStatus(Session session, WeenieError weenieError = WeenieError.BadParam)
            : base(GameEventType.HouseStatus, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(weenieError)))
        {
        }
    }
}
