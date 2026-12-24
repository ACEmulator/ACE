namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Makes another member the leader of the fellowship.
    /// </summary>
    public readonly record struct GameActionFellowshipAssignNewLeader(uint PlayerId) : IGameAction<GameActionFellowshipAssignNewLeader>
    {
        public static GameActionType ActionType => GameActionType.FellowshipAssignNewLeader;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(PlayerId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionFellowshipAssignNewLeader message)
        {
            var playerId = reader.ReadUInt32();

            message = new GameActionFellowshipAssignNewLeader(playerId);

            return !reader.Failed;
        }
    }
}
