using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The answer to the player's request for their allegiance is complete.
    /// </summary>
    /// <param name="Error">None when it went well.</param>
    public readonly record struct GameEventAllegianceAllegianceUpdateDone(WeenieError Error) : IGameEvent<GameEventAllegianceAllegianceUpdateDone>
    {
        public static GameEventType EventType => GameEventType.AllegianceAllegianceUpdateDone;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Error);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventAllegianceAllegianceUpdateDone message)
        {
            var error = (WeenieError)reader.ReadUInt32();

            message = new GameEventAllegianceAllegianceUpdateDone(error);

            return !reader.Failed;
        }
    }
}
