using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The answer to the player's request to join a game of chess.
    /// </summary>
    /// <param name="Color">The player's team, or -1 when they could not join.</param>
    public readonly record struct GameEventJoinGameResponse(uint BoardId, ChessColor Color) : IGameEvent<GameEventJoinGameResponse>
    {
        public static GameEventType EventType => GameEventType.JoinGameResponse;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BoardId);
            writer.WriteInt32((int)Color);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventJoinGameResponse message)
        {
            var boardId = reader.ReadUInt32();
            var color = (ChessColor)reader.ReadInt32();

            message = new GameEventJoinGameResponse(boardId, color);

            return !reader.Failed;
        }
    }
}
