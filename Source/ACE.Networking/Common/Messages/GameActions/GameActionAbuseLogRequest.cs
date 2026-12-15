namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Reports a player for abuse. ACE has no handler for it.<para />
    /// retail: CM_Character::Event_AbuseLogRequest
    /// </summary>
    /// <param name="Target">The name of the player.</param>
    public readonly record struct GameActionAbuseLogRequest(string Target, int Status, string Complaint) : IGameAction<GameActionAbuseLogRequest>
    {
        public static GameActionType ActionType => GameActionType.AbuseLogRequest;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Target);
            writer.WriteInt32(Status);
            writer.WriteString16(Complaint);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionAbuseLogRequest message)
        {
            var target = reader.ReadString16();
            var status = reader.ReadInt32();
            var complaint = reader.ReadString16();

            message = new GameActionAbuseLogRequest(target, status, complaint);

            return !reader.Failed;
        }
    }
}
