using ACE.Database.Models.Shard;
using ACE.Server.Network.Structure;

using Definition = ACE.Networking.Common.Messages.GameEvents.GameEventSendClientContractTracker;

namespace ACE.Server.Network.GameEvent.Events
{
    public class GameEventSendClientContractTracker : GameEventMessage
    {
        public GameEventSendClientContractTracker(Session session, CharacterPropertiesContractRegistry contract)
            : base(GameEventType.SendClientContractTracker, GameMessageGroup.UIQueue, session, Build(session, contract))
        {
        }

        private static byte[] Build(Session session, CharacterPropertiesContractRegistry contract)
        {
            var contractTracker = new ContractTracker(session.Player, contract);

            return BuildEvent(session, new Definition(contractTracker.ToDefinition(), contractTracker.DeleteContract, contractTracker.SetAsDisplayContract));
        }
    }
}
