namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Something about the account or its characters failed. The client shows the text that it has for the number.
    /// </summary>
    public readonly record struct GameMessageCharacterError(CharacterError Error) : IGameMessage<GameMessageCharacterError>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.CharacterError;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Error);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageCharacterError message)
        {
            var error = (CharacterError)reader.ReadUInt32();

            message = new GameMessageCharacterError(error);

            return !reader.Failed;
        }
    }
}
