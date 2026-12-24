using ACE.Entity.Enum;
using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The other player of a game of chess has moved.
    /// </summary>
    /// <param name="Team">The side that moved.</param>
    public readonly record struct GameEventOpponentTurn(uint BoardId, ChessColor Team, GameMoveData Move) : IGameEvent<GameEventOpponentTurn>
    {
        public static GameEventType EventType => GameEventType.OpponentTurn;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(BoardId);
            writer.WriteInt32((int)Team);
            Move.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventOpponentTurn message)
        {
            var boardId = reader.ReadUInt32();
            var team = (ChessColor)reader.ReadInt32();
            var move = GameMoveData.Read(ref reader);

            message = new GameEventOpponentTurn(boardId, team, move);

            return !reader.Failed;
        }
    }
}
