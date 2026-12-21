namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Empties the friends list.
    /// </summary>
    public readonly record struct GameActionRemoveAllFriends : IGameAction<GameActionRemoveAllFriends>
    {
        public static GameActionType ActionType => GameActionType.RemoveAllFriends;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRemoveAllFriends message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
