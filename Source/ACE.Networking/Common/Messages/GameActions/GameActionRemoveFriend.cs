namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Takes a character off the friends list.
    /// </summary>
    public readonly record struct GameActionRemoveFriend(uint FriendId) : IGameAction<GameActionRemoveFriend>
    {
        public static GameActionType ActionType => GameActionType.RemoveFriend;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(FriendId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRemoveFriend message)
        {
            var friendId = reader.ReadUInt32();

            message = new GameActionRemoveFriend(friendId);

            return !reader.Failed;
        }
    }
}
