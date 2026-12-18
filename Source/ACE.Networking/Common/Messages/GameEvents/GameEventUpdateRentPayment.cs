using System.Collections.Generic;

using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The rent of the house of the player's character, and how much of it has been paid.
    /// </summary>
    public readonly record struct GameEventUpdateRentPayment(IReadOnlyList<HousePayment> Rent) : IGameEvent<GameEventUpdateRentPayment>
    {
        public static GameEventType EventType => GameEventType.UpdateRentPayment;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteList(Rent);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventUpdateRentPayment message)
        {
            var rent = reader.ReadList<HousePayment>();

            message = new GameEventUpdateRentPayment(rent);

            return !reader.Failed;
        }
    }
}
