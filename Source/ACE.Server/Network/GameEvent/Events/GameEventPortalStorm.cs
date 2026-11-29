using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using ACE.Networking.Common;
using ACE.Networking.Common.GameEvent;

namespace ACE.Server.Network.GameEvent.Events
{
    class GameEventPortalStorm : GameEventMessage
    {
        public GameEventPortalStorm(Session session)
            : base(GameEventType.MiscPortalStorm, GameMessageGroup.UIQueue, session, 4)
        {
        }
    }
}
