using System.Collections.Generic;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Pays rent for a house with things that the character has.
    /// </summary>
    /// <param name="SlumlordId">The sign of the house.</param>
    /// <param name="Items">The things to pay with.</param>
    public readonly record struct GameActionRentHouse(uint SlumlordId, IReadOnlyList<uint> Items) : IGameAction<GameActionRentHouse>
    {
        public static GameActionType ActionType => GameActionType.RentHouse;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(SlumlordId);
            writer.WriteUInt32List(Items);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRentHouse message)
        {
            var slumlordId = reader.ReadUInt32();
            var items = reader.ReadUInt32List();

            message = new GameActionRentHouse(slumlordId, items);

            return !reader.Failed;
        }
    }
}
