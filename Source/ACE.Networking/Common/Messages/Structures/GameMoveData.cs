using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// A move in a game of chess. The kind of move decides which of the values are sent: the others are not, and are zero after a read.<para />
    /// retail: GameMoveData::Pack, GameMoveData::UnPack
    /// </summary>
    /// <param name="FromX">Sent for a move from a square to a square.</param>
    /// <param name="FromY">Sent for a move from a square to a square.</param>
    /// <param name="ToX">Sent for a move to a square, with or without the square that it is from.</param>
    /// <param name="ToY">Sent for a move to a square, with or without the square that it is from.</param>
    /// <param name="PieceId">Sent for the choice of a piece.</param>
    public readonly record struct GameMoveData(ChessMoveType Type, uint PlayerId, int FromX, int FromY, int ToX, int ToY, uint PieceId) : IMessageStructure<GameMoveData>
    {
        public static int MinSize => 8;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Type);
            writer.WriteUInt32(PlayerId);

            switch (Type)
            {
                case ChessMoveType.Grid:
                    writer.WriteInt32(ToX);
                    writer.WriteInt32(ToY);
                    break;

                case ChessMoveType.FromTo:
                    writer.WriteInt32(FromX);
                    writer.WriteInt32(FromY);
                    writer.WriteInt32(ToX);
                    writer.WriteInt32(ToY);
                    break;

                case ChessMoveType.SelectedPiece:
                    writer.WriteUInt32(PieceId);
                    break;
            }
        }

        public static GameMoveData Read(ref MessageReader reader)
        {
            var type = (ChessMoveType)reader.ReadUInt32();
            var playerId = reader.ReadUInt32();

            switch (type)
            {
                case ChessMoveType.Grid:
                    var x = reader.ReadInt32();

                    return new GameMoveData(type, playerId, 0, 0, x, reader.ReadInt32(), 0);

                case ChessMoveType.FromTo:
                    var fromX = reader.ReadInt32();
                    var fromY = reader.ReadInt32();
                    var toX = reader.ReadInt32();

                    return new GameMoveData(type, playerId, fromX, fromY, toX, reader.ReadInt32(), 0);

                case ChessMoveType.SelectedPiece:
                    return new GameMoveData(type, playerId, 0, 0, 0, 0, reader.ReadUInt32());

                default:
                    return new GameMoveData(type, playerId, 0, 0, 0, 0, 0);
            }
        }
    }
}
