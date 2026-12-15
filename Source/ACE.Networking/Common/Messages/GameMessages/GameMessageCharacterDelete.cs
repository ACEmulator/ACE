namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// The character was marked for deletion: the character list follows.
    /// </summary>
    public readonly record struct GameMessageCharacterDelete : IGameMessage<GameMessageCharacterDelete>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.CharacterDelete;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageCharacterDelete message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
