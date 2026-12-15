using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The player's examination of an object is over.
    /// </summary>
    public readonly record struct GameEventItemAppraiseDone(WeenieError Error) : IGameEvent<GameEventItemAppraiseDone>
    {
        public static GameEventType EventType => GameEventType.ItemAppraiseDone;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Error);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventItemAppraiseDone message)
        {
            var error = (WeenieError)reader.ReadUInt32();

            message = new GameEventItemAppraiseDone(error);

            return !reader.Failed;
        }
    }
}
