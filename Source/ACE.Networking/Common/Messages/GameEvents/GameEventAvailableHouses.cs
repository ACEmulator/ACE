using System.Collections.Generic;

using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// Houses of a kind that can be bought: the answer to a request for a list of them.
    /// </summary>
    /// <param name="Locations">The landblock of each house.</param>
    /// <param name="TotalAvailable">How many there are in all.</param>
    public readonly record struct GameEventAvailableHouses(HouseType Type, IReadOnlyList<uint> Locations, int TotalAvailable) : IGameEvent<GameEventAvailableHouses>
    {
        public static GameEventType EventType => GameEventType.AvailableHouses;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Type);
            writer.WriteUInt32List(Locations);
            writer.WriteInt32(TotalAvailable);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventAvailableHouses message)
        {
            var type = (HouseType)reader.ReadUInt32();
            var locations = reader.ReadUInt32List();
            var totalAvailable = reader.ReadInt32();

            message = new GameEventAvailableHouses(type, locations, totalAvailable);

            return !reader.Failed;
        }
    }
}
