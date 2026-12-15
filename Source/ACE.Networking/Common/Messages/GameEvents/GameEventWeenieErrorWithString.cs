using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameEvents
{
    /// <summary>
    /// The server's word that something failed or can't be done, as a number and a text to put into the client's line for the number, such as a name.<para />
    /// retail: CM_Communication::DispatchUI_WeenieErrorWithString
    /// </summary>
    public readonly record struct GameEventWeenieErrorWithString(WeenieErrorWithString Error, string Text) : IGameEvent<GameEventWeenieErrorWithString>
    {
        public static GameEventType EventType => GameEventType.WeenieErrorWithString;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Error);
            writer.WriteString16(Text);
        }

        public static bool TryRead(ref MessageReader reader, out GameEventWeenieErrorWithString message)
        {
            var error = (WeenieErrorWithString)reader.ReadUInt32();
            var text = reader.ReadString16();

            message = new GameEventWeenieErrorWithString(error, text);

            return !reader.Failed;
        }
    }
}
