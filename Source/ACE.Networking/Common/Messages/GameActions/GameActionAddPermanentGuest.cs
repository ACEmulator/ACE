namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Makes a character a guest of the player's house.
    /// </summary>
    public readonly record struct GameActionAddPermanentGuest(string GuestName) : IGameAction<GameActionAddPermanentGuest>
    {
        public static GameActionType ActionType => GameActionType.AddPermanentGuest;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(GuestName);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAddPermanentGuest message)
        {
            var guestName = reader.ReadString16();

            message = new GameActionAddPermanentGuest(guestName);

            return !reader.Failed;
        }
    }
}
