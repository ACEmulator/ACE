using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Stops listening to one of the game's own channels.
    /// </summary>
    public readonly record struct GameActionRemoveChannel(Channel Channel) : IGameAction<GameActionRemoveChannel>
    {
        public static GameActionType ActionType => GameActionType.RemoveChannel;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Channel);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRemoveChannel message)
        {
            var channel = (Channel)reader.ReadUInt32();

            message = new GameActionRemoveChannel(channel);

            return !reader.Failed;
        }
    }
}
