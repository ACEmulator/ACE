using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The house of the player's character, sent when it logs in and when the house changes.
    /// </summary>
    public readonly record struct GameEventHouseData(HouseData Data) : IGameEvent<GameEventHouseData>
    {
        public static GameEventType EventType => GameEventType.HouseData;

        public void Write(ref MessageWriter writer)
        {
            Data.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventHouseData message)
        {
            var data = HouseData.Read(ref reader);

            message = new GameEventHouseData(data);

            return !reader.Failed;
        }
    }
}
