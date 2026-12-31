using ACE.Server.Network.Structure;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventAllegianceInfoResponse;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventAllegianceInfoResponse : GameEventMessage
    {
        public GameEventAllegianceInfoResponse(Session session, uint playerGuid, AllegianceProfile profile)
            : base(GameEventType.AllegianceInfoResponse, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(playerGuid, profile.ToDefinition())))
        {
        }
    }
}
