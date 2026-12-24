using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// Who has access to the house of the player's character.
    /// </summary>
    public readonly record struct GameEventUpdateHAR(HouseAccess Access) : IGameEvent<GameEventUpdateHAR>
    {
        public static GameEventType EventType => GameEventType.UpdateHAR;

        public void Write(ref MessageWriter writer)
        {
            Access.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventUpdateHAR message)
        {
            var access = HouseAccess.Read(ref reader);

            message = new GameEventUpdateHAR(access);

            return !reader.Failed;
        }
    }
}
