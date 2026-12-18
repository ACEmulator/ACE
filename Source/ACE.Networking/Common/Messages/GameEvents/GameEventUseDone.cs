using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The player's use of an object is over.
    /// </summary>
    /// <param name="Error">None when it went well.</param>
    public readonly record struct GameEventUseDone(WeenieError Error) : IGameEvent<GameEventUseDone>
    {
        public static GameEventType EventType => GameEventType.UseDone;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Error);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventUseDone message)
        {
            var error = (WeenieError)reader.ReadUInt32();

            message = new GameEventUseDone(error);

            return !reader.Failed;
        }
    }
}
