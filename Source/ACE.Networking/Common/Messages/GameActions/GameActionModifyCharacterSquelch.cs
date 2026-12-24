using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Squelches a character, or no longer.
    /// </summary>
    public readonly record struct GameActionModifyCharacterSquelch(
        bool Squelch,
        uint PlayerId,
        string PlayerName,
        ChatMessageType Type) : IGameAction<GameActionModifyCharacterSquelch>
    {
        public static GameActionType ActionType => GameActionType.ModifyCharacterSquelch;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)(Squelch ? 1 : 0));
            writer.WriteUInt32(PlayerId);
            writer.WriteString16(PlayerName);
            writer.WriteUInt32((uint)Type);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionModifyCharacterSquelch message)
        {
            var squelch = reader.ReadUInt32() != 0;
            var playerId = reader.ReadUInt32();
            var playerName = reader.ReadString16();
            var type = (ChatMessageType)reader.ReadUInt32();

            message = new GameActionModifyCharacterSquelch(squelch, playerId, playerName, type);

            return !reader.Failed;
        }
    }
}
