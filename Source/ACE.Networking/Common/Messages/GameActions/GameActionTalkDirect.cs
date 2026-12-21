namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// Says something to one object, by its id.<para />
    /// retail: CM_Communication::Event_TalkDirect
    /// </summary>
    public readonly record struct GameActionTalkDirect(string Text, uint TargetId) : IGameAction<GameActionTalkDirect>
    {
        public static GameActionType ActionType => GameActionType.TalkDirect;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteString16(Text);
            writer.WriteUInt32(TargetId);
        }

        public static bool TryRead(ref MessageReader reader, out GameActionTalkDirect message)
        {
            var text = reader.ReadString16();
            var targetId = reader.ReadUInt32();

            message = new GameActionTalkDirect(text, targetId);

            return !reader.Failed;
        }
    }
}
