using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The allegiance of the player's character, sent when it logs in and whenever the allegiance changes.
    /// </summary>
    /// <param name="Rank">The character's rank in its allegiance.</param>
    public readonly record struct GameEventAllegianceUpdate(uint Rank, AllegianceProfile Profile) : IGameEvent<GameEventAllegianceUpdate>
    {
        public static GameEventType EventType => GameEventType.AllegianceUpdate;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(Rank);
            Profile.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventAllegianceUpdate message)
        {
            var rank = reader.ReadUInt32();
            var profile = AllegianceProfile.Read(ref reader);

            message = new GameEventAllegianceUpdate(rank, profile);

            return !reader.Failed;
        }
    }
}
