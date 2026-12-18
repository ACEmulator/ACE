using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// One of the contracts of the player's character has changed.
    /// </summary>
    /// <param name="DeleteContract">Whether the client is to take the contract off its list.</param>
    /// <param name="SetAsDisplayContract">Whether the client is to show this contract.</param>
    public readonly record struct GameEventSendClientContractTracker(
        ContractTracker Tracker,
        bool DeleteContract,
        bool SetAsDisplayContract) : IGameEvent<GameEventSendClientContractTracker>
    {
        public static GameEventType EventType => GameEventType.SendClientContractTracker;

        public void Write(ref MessageWriter writer)
        {
            Tracker.Write(ref writer);
            writer.WriteUInt32((uint)(DeleteContract ? 1 : 0));
            writer.WriteUInt32((uint)(SetAsDisplayContract ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameEventSendClientContractTracker message)
        {
            var tracker = ContractTracker.Read(ref reader);
            var deleteContract = reader.ReadUInt32() != 0;
            var setAsDisplayContract = reader.ReadUInt32() != 0;

            message = new GameEventSendClientContractTracker(tracker, deleteContract, setAsDisplayContract);

            return !reader.Failed;
        }
    }
}
