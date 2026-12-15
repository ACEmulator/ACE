namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// No guest may use the storage of the player's house any longer.
    /// </summary>
    public readonly record struct GameActionRemoveAllStoragePermission : IGameAction<GameActionRemoveAllStoragePermission>
    {
        public static GameActionType ActionType => GameActionType.RemoveAllStoragePermission;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRemoveAllStoragePermission message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
