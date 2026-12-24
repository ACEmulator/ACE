using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameActions
{
    /// <summary>
    /// The player's answer to a confirmation.
    /// </summary>
    /// <param name="ContextId">As it came with the request.</param>
    public readonly record struct GameActionConfirmationResponse(ConfirmationType Type, uint ContextId, bool Accepted) : IGameAction<GameActionConfirmationResponse>
    {
        public static GameActionType ActionType => GameActionType.ConfirmationResponse;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Type);
            writer.WriteUInt32(ContextId);
            writer.WriteUInt32((uint)(Accepted ? 1 : 0));
        }

        public static bool TryRead(ref MessageReader reader, out GameActionConfirmationResponse message)
        {
            var type = (ConfirmationType)reader.ReadUInt32();
            var contextId = reader.ReadUInt32();
            var accepted = reader.ReadUInt32() != 0;

            message = new GameActionConfirmationResponse(type, contextId, accepted);

            return !reader.Failed;
        }
    }
}
