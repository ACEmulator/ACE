using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The answer to the player's move in a game of chess.
    /// </summary>
    public readonly record struct GameEventMoveResponse(uint BoardId, ChessMoveResult Result) : IGameEvent<GameEventMoveResponse>
    {
        public static GameEventType EventType => GameEventType.MoveResponse;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BoardId);
            writer.WriteInt32((int)Result);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventMoveResponse message)
        {
            var boardId = reader.ReadUInt32();
            var result = (ChessMoveResult)reader.ReadInt32();

            message = new GameEventMoveResponse(boardId, result);

            return !reader.Failed;
        }
    }
}
