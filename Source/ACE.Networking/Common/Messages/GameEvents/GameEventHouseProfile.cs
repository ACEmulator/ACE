using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// What the sign of a house tells: the answer to the use of its sign.
    /// </summary>
    /// <param name="SlumlordId">The sign.</param>
    public readonly record struct GameEventHouseProfile(uint SlumlordId, HouseProfile Profile) : IGameEvent<GameEventHouseProfile>
    {
        public static GameEventType EventType => GameEventType.HouseProfile;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(SlumlordId);
            Profile.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventHouseProfile message)
        {
            var slumlordId = reader.ReadUInt32();
            var profile = HouseProfile.Read(ref reader);

            message = new GameEventHouseProfile(slumlordId, profile);

            return !reader.Failed;
        }
    }
}
