using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// Asks the player to confirm something, in a window with yes and no.
    /// </summary>
    /// <param name="ContextId">Comes back with the answer.</param>
    public readonly record struct GameEventCharacterConfirmationRequest(
        ConfirmationType Type,
        uint ContextId,
        string Text) : IGameEvent<GameEventCharacterConfirmationRequest>
    {
        public static GameEventType EventType => GameEventType.CharacterConfirmationRequest;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Type);
            writer.WriteUInt32(ContextId);
            writer.WriteString16(Text);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventCharacterConfirmationRequest message)
        {
            var type = (ConfirmationType)reader.ReadUInt32();
            var contextId = reader.ReadUInt32();
            var text = reader.ReadString16();

            message = new GameEventCharacterConfirmationRequest(type, contextId, text);

            return !reader.Failed;
        }
    }
}
