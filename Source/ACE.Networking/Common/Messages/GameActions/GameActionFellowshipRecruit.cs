namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks a player into the fellowship.
    /// </summary>
    public readonly record struct GameActionFellowshipRecruit(uint PlayerId) : IGameAction<GameActionFellowshipRecruit>
    {
        public static GameActionType ActionType => GameActionType.FellowshipRecruit;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(PlayerId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionFellowshipRecruit message)
        {
            var playerId = reader.ReadUInt32();

            message = new GameActionFellowshipRecruit(playerId);

            return !reader.Failed;
        }
    }
}
