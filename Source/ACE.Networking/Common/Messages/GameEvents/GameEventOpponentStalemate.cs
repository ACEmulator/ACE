using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The opponent in a game of chess offers a stalemate, or takes the offer back.
    /// </summary>
    public readonly record struct GameEventOpponentStalemate(uint BoardId, ChessColor Color, bool Offered) : IGameEvent<GameEventOpponentStalemate>
    {
        public static GameEventType EventType => GameEventType.OpponentStalemate;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BoardId);
            writer.WriteInt32((int)Color);
            writer.WriteUInt32((uint)(Offered ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameEventOpponentStalemate message)
        {
            var boardId = reader.ReadUInt32();
            var color = (ChessColor)reader.ReadInt32();
            var offered = reader.ReadUInt32() != 0;

            message = new GameEventOpponentStalemate(boardId, color, offered);

            return !reader.Failed;
        }
    }
}
