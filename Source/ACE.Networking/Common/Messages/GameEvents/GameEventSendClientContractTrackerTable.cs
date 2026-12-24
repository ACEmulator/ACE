using System.Collections.Generic;

using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// All of the contracts of the player's character.
    /// </summary>
    public readonly record struct GameEventSendClientContractTrackerTable(
        IReadOnlyList<ContractTrackerEntry> Contracts) : IGameEvent<GameEventSendClientContractTrackerTable>
    {
        public static GameEventType EventType => GameEventType.SendClientContractTrackerTable;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteTable(Contracts, 32);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventSendClientContractTrackerTable message)
        {
            var contracts = reader.ReadTable<ContractTrackerEntry>();

            message = new GameEventSendClientContractTrackerTable(contracts);

            return !reader.Failed;
        }
    }
}
