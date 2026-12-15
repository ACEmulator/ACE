using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The allegiance of another character, which an officer has asked about.
    /// </summary>
    /// <param name="CharacterId">The character asked about.</param>
    public readonly record struct GameEventAllegianceInfoResponse(uint CharacterId, AllegianceProfile Profile) : IGameEvent<GameEventAllegianceInfoResponse>
    {
        public static GameEventType EventType => GameEventType.AllegianceInfoResponse;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(CharacterId);
            Profile.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventAllegianceInfoResponse message)
        {
            var characterId = reader.ReadUInt32();
            var profile = AllegianceProfile.Read(ref reader);

            message = new GameEventAllegianceInfoResponse(characterId, profile);

            return !reader.Failed;
        }
    }
}
