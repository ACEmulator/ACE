namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// The server's go-ahead: the client names the character that is to enter the world.
    /// </summary>
    public readonly record struct GameMessageCharacterEnterWorldServerReady : IGameMessage<GameMessageCharacterEnterWorldServerReady>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.CharacterEnterWorldServerReady;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageCharacterEnterWorldServerReady message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
