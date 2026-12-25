using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventPopupString;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventPopupString : GameEventMessage
    {
        public GameEventPopupString(Session session, string message)
            : base(GameEventType.PopupString, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(message)))
        {
        }
    }
}
