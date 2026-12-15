namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Adds a character to the friends list.
    /// </summary>
    /// <param name="FriendName">As the player typed it, so it can have spaces around it.</param>
    public readonly record struct GameActionAddFriend(string FriendName) : IGameAction<GameActionAddFriend>
    {
        public static GameActionType ActionType => GameActionType.AddFriend;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(FriendName);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAddFriend message)
        {
            var friendName = reader.ReadString16();

            message = new GameActionAddFriend(friendName);

            return !reader.Failed;
        }
    }
}
