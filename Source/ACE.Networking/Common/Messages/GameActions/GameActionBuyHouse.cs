using System.Collections.Generic;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Buys a house with things that the character has.
    /// </summary>
    /// <param name="SlumlordId">The sign of the house.</param>
    /// <param name="Items">The things to pay with.</param>
    public readonly record struct GameActionBuyHouse(uint SlumlordId, IReadOnlyList<uint> Items) : IGameAction<GameActionBuyHouse>
    {
        public static GameActionType ActionType => GameActionType.BuyHouse;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(SlumlordId);
            writer.WriteUInt32List(Items);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionBuyHouse message)
        {
            var slumlordId = reader.ReadUInt32();
            var items = reader.ReadUInt32List();

            message = new GameActionBuyHouse(slumlordId, items);

            return !reader.Failed;
        }
    }
}
