using System;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventUpdateTitle;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventUpdateTitle : GameEventMessage
    {
        public GameEventUpdateTitle(Session session, uint title, bool setAsDisplayTitle = false)
            : base(GameEventType.UpdateTitle, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(title, setAsDisplayTitle)))
        {
        }
    }
}
