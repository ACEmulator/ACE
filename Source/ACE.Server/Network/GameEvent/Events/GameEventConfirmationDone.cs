using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventCharacterConfirmationDone;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventConfirmationDone : GameEventMessage
    {
        public GameEventConfirmationDone(Session session, ConfirmationType confirmationType, uint contextId)
            : base(GameEventType.CharacterConfirmationDone, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(confirmationType, contextId)))
        {
        }
    }
}
