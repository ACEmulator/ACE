using ACE.Entity.Enum;
using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// A member of the fellowship has joined or has changed.
    /// </summary>
    public readonly record struct GameEventFellowshipUpdateFellow(Fellow Fellow, FellowUpdateType UpdateType) : IGameEvent<GameEventFellowshipUpdateFellow>
    {
        public static GameEventType EventType => GameEventType.FellowshipUpdateFellow;

        public void Write(ref MessageWriter writer)
        {
            Fellow.Write(ref writer);
            writer.WriteUInt32((uint)UpdateType);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventFellowshipUpdateFellow message)
        {
            var fellow = Fellow.Read(ref reader);
            var updateType = (FellowUpdateType)reader.ReadUInt32();

            message = new GameEventFellowshipUpdateFellow(fellow, updateType);

            return !reader.Failed;
        }
    }
}
