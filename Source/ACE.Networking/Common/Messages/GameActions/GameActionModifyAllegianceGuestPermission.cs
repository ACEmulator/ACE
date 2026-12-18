namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Makes the allegiance guests of the player's house, or no longer.
    /// </summary>
    public readonly record struct GameActionModifyAllegianceGuestPermission(bool Add) : IGameAction<GameActionModifyAllegianceGuestPermission>
    {
        public static GameActionType ActionType => GameActionType.ModifyAllegianceGuestPermission;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)(Add ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameActionModifyAllegianceGuestPermission message)
        {
            var add = reader.ReadUInt32() != 0;

            message = new GameActionModifyAllegianceGuestPermission(add);

            return !reader.Failed;
        }
    }
}
