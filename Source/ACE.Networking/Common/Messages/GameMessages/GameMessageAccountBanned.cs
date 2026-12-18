namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// The account is banned. The client tells the player so and for how long.<para />
    /// retail: CPlayerSystem::Handle_AccountBanned
    /// </summary>
    /// <param name="SecondsLeft">For how long the ban still lasts.</param>
    /// <param name="Reason">Text to add to the client's own, or null to not send any.</param>
    public readonly record struct GameMessageAccountBanned(uint SecondsLeft, string Reason) : IGameMessage<GameMessageAccountBanned>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.AccountBanned;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(SecondsLeft);

            if (Reason != null)
                writer.WriteString16(Reason);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageAccountBanned message)
        {
            var secondsLeft = reader.ReadUInt32();
            var reason = reader.Remaining > 0 ? reader.ReadString16() : null;

            message = new GameMessageAccountBanned(secondsLeft, reason);

            return !reader.Failed;
        }
    }
}
