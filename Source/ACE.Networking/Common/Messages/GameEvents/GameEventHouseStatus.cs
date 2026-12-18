using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The answer to something that the player did with a house.
    /// </summary>
    public readonly record struct GameEventHouseStatus(WeenieError Error) : IGameEvent<GameEventHouseStatus>
    {
        public static GameEventType EventType => GameEventType.HouseStatus;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Error);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventHouseStatus message)
        {
            var error = (WeenieError)reader.ReadUInt32();

            message = new GameEventHouseStatus(error);

            return !reader.Failed;
        }
    }
}
