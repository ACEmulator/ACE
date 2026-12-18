using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// A confirmation that the player was asked for is no longer wanted.
    /// </summary>
    public readonly record struct GameEventCharacterConfirmationDone(ConfirmationType Type, uint ContextId) : IGameEvent<GameEventCharacterConfirmationDone>
    {
        public static GameEventType EventType => GameEventType.CharacterConfirmationDone;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Type);
            writer.WriteUInt32(ContextId);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventCharacterConfirmationDone message)
        {
            var type = (ConfirmationType)reader.ReadUInt32();
            var contextId = reader.ReadUInt32();

            message = new GameEventCharacterConfirmationDone(type, contextId);

            return !reader.Failed;
        }
    }
}
