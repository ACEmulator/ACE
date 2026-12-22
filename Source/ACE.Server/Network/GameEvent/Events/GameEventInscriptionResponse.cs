using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventGetInscriptionResponse;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventInscriptionResponse : GameEventMessage
    {
        /// <summary>
        /// THIS EVENT IS DEPRECIATED AND HAS NO HANDLER IN ACCLIENT
        /// </summary>
        public GameEventInscriptionResponse(Session session, WorldObject worldObject)
            : base(GameEventType.GetInscriptionResponse, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(
                worldObject.Guid.Full,
                worldObject.Inscription,
                session.Player.Guid.Full,
                worldObject.ScribeName,
                worldObject.ScribeAccount)))
        {
        }
    }
}
