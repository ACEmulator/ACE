namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Lets a guest use the storage of the player's house, or no longer.
    /// </summary>
    public readonly record struct GameActionChangeStoragePermission(string GuestName, bool Allowed) : IGameAction<GameActionChangeStoragePermission>
    {
        public static GameActionType ActionType => GameActionType.ChangeStoragePermission;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(GuestName);
            writer.WriteUInt32((uint)(Allowed ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameActionChangeStoragePermission message)
        {
            var guestName = reader.ReadString16();
            var allowed = reader.ReadUInt32() != 0;

            message = new GameActionChangeStoragePermission(guestName, allowed);

            return !reader.Failed;
        }
    }
}
