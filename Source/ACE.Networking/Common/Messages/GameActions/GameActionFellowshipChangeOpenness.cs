namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Lets every member recruit, or the leader only.
    /// </summary>
    public readonly record struct GameActionFellowshipChangeOpenness(bool Open) : IGameAction<GameActionFellowshipChangeOpenness>
    {
        public static GameActionType ActionType => GameActionType.FellowshipChangeOpenness;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)(Open ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameActionFellowshipChangeOpenness message)
        {
            var open = reader.ReadUInt32() != 0;

            message = new GameActionFellowshipChangeOpenness(open);

            return !reader.Failed;
        }
    }
}
