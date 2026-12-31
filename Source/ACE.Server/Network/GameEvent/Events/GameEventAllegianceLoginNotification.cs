using System;
using System.Collections.Generic;
using System.Text;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventAllegianceLoginNotification;

namespace ACE.Server.Network.GameEvent.Events
{
    class GameEventAllegianceLoginNotification : GameEventMessage
    {
        public GameEventAllegianceLoginNotification(Session session, uint playerGuid, bool isLoggedIn)
            : base (GameEventType.AllegianceLoginNotification, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(playerGuid, isLoggedIn)))
        {
        }
    }
}
