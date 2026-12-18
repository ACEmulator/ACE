namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Asks whether the server is ready for a character to enter the world. The server answers with its go-ahead.
    /// </summary>
    public readonly record struct GameMessageCharacterEnterWorldRequest : IGameMessage<GameMessageCharacterEnterWorldRequest>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.CharacterEnterWorldRequest;

        public static GameMessageGroup Queue => GameMessageGroup.LoginQueue;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageCharacterEnterWorldRequest message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
