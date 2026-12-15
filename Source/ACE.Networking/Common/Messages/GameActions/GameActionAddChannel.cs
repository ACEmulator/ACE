using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Starts listening to one of the game's own channels.
    /// </summary>
    public readonly record struct GameActionAddChannel(Channel Channel) : IGameAction<GameActionAddChannel>
    {
        public static GameActionType ActionType => GameActionType.AddChannel;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Channel);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAddChannel message)
        {
            var channel = (Channel)reader.ReadUInt32();

            message = new GameActionAddChannel(channel);

            return !reader.Failed;
        }
    }
}
