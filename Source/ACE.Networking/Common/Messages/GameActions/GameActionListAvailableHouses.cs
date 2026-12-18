using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks which houses of a type can be bought.
    /// </summary>
    public readonly record struct GameActionListAvailableHouses(HouseType Type) : IGameAction<GameActionListAvailableHouses>
    {
        public static GameActionType ActionType => GameActionType.ListAvailableHouses;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Type);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionListAvailableHouses message)
        {
            var type = (HouseType)reader.ReadUInt32();

            message = new GameActionListAvailableHouses(type);

            return !reader.Failed;
        }
    }
}
