using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventMiscPortalStorm;

namespace ACE.Server.Network.GameEvent.Events
{
    class GameEventPortalStorm : GameEventMessage
    {
        public GameEventPortalStorm(Session session)
            : base(GameEventType.MiscPortalStorm, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition()))
        {
        }
    }
}
