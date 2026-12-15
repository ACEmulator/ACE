namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// The character has left the world: the client goes back to its character list.
    /// </summary>
    public readonly record struct GameMessageCharacterLogOff : IGameMessage<GameMessageCharacterLogOff>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.CharacterLogOff;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageCharacterLogOff message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
