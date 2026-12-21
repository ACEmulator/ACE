namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Lets the allegiance use the storage of the player's house, or no longer.
    /// </summary>
    public readonly record struct GameActionModifyAllegianceStoragePermission(bool Add) : IGameAction<GameActionModifyAllegianceStoragePermission>
    {
        public static GameActionType ActionType => GameActionType.ModifyAllegianceStoragePermission;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)(Add ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameActionModifyAllegianceStoragePermission message)
        {
            var add = reader.ReadUInt32() != 0;

            message = new GameActionModifyAllegianceStoragePermission(add);

            return !reader.Failed;
        }
    }
}
