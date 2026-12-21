using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The server's word that something failed or can't be done, as a number. The client shows the line of text that it has for the number.<para />
    /// retail: CM_Communication::DispatchUI_WeenieError
    /// </summary>
    public readonly record struct GameEventWeenieError(WeenieError Error) : IGameEvent<GameEventWeenieError>
    {
        public static GameEventType EventType => GameEventType.WeenieError;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Error);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventWeenieError message)
        {
            var error = (WeenieError)reader.ReadUInt32();

            message = new GameEventWeenieError(error);

            return !reader.Failed;
        }
    }
}
