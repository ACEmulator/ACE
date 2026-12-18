using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Asks who listens to one of the game's own channels.
    /// </summary>
    public readonly record struct GameActionListChannels(Channel Channel) : IGameAction<GameActionListChannels>
    {
        public static GameActionType ActionType => GameActionType.ListChannels;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Channel);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionListChannels message)
        {
            var channel = (Channel)reader.ReadUInt32();

            message = new GameActionListChannels(channel);

            return !reader.Failed;
        }
    }
}
