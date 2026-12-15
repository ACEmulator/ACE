using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Squelches a kind of text from everyone, or no longer.
    /// </summary>
    public readonly record struct GameActionModifyGlobalSquelch(bool Squelch, ChatMessageType Type) : IGameAction<GameActionModifyGlobalSquelch>
    {
        public static GameActionType ActionType => GameActionType.ModifyGlobalSquelch;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)(Squelch ? 1 : 0));
            writer.WriteUInt32((uint)Type);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionModifyGlobalSquelch message)
        {
            var squelch = reader.ReadUInt32() != 0;
            var type = (ChatMessageType)reader.ReadUInt32();

            message = new GameActionModifyGlobalSquelch(squelch, type);

            return !reader.Failed;
        }
    }
}
