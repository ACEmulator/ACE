namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// A character is no longer a guest of the player's house.
    /// </summary>
    public readonly record struct GameActionRemovePermanentGuest(string GuestName) : IGameAction<GameActionRemovePermanentGuest>
    {
        public static GameActionType ActionType => GameActionType.RemovePermanentGuest;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(GuestName);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionRemovePermanentGuest message)
        {
            var guestName = reader.ReadString16();

            message = new GameActionRemovePermanentGuest(guestName);

            return !reader.Failed;
        }
    }
}
