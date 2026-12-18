namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// A player has died. Everyone nearby gets it, and the one who died too.
    /// </summary>
    public readonly record struct GameMessagePlayerKilled(string Text, uint VictimId, uint KillerId) : IGameMessage<GameMessagePlayerKilled>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PlayerKilled;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Text);
            writer.WriteUInt32(VictimId);
            writer.WriteUInt32(KillerId);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePlayerKilled message)
        {
            var text = reader.ReadString16();
            var victimId = reader.ReadUInt32();
            var killerId = reader.ReadUInt32();

            message = new GameMessagePlayerKilled(text, victimId, killerId);

            return !reader.Failed;
        }
    }
}
