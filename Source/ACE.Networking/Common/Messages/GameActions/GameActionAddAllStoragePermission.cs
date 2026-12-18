namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Lets every guest use the storage of the player's house.
    /// </summary>
    public readonly record struct GameActionAddAllStoragePermission : IGameAction<GameActionAddAllStoragePermission>
    {
        public static GameActionType ActionType => GameActionType.AddAllStoragePermission;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAddAllStoragePermission message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
