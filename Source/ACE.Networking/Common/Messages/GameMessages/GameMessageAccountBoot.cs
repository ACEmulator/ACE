namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// The server is dropping the client. The client tells the player that the account was logged off.<para />
    /// retail: CPlayerSystem::Handle_AccountBooted
    /// </summary>
    /// <param name="Reason">Text to add to the client's own, or null to not send any.</param>
    public readonly record struct GameMessageAccountBoot(string Reason) : IGameMessage<GameMessageAccountBoot>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.AccountBoot;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            if (Reason != null)
                writer.WriteString16(Reason);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageAccountBoot message)
        {
            var reason = reader.Remaining > 0 ? reader.ReadString16() : null;

            message = new GameMessageAccountBoot(reason);

            return !reader.Failed;
        }
    }
}
