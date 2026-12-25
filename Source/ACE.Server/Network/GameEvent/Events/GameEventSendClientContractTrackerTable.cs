using ACE.Networking.Common.Messages.Structures;
using ACE.Server.Network.Structure;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventSendClientContractTrackerTable;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventSendClientContractTrackerTable : GameEventMessage
    {
        public GameEventSendClientContractTrackerTable(Session session)
            : base(GameEventType.SendClientContractTrackerTable, GameMessageGroup.UIQueue, session, BuildEvent(session, new Definition(session.Player.ContractManager.ContractTrackerTable.ToTable(32, (id, tracker) => new ContractTrackerEntry(id, tracker.ToDefinition())))))
        {
        }
    }
}
