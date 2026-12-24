namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Asks the server what version it is. The client sends it for an admin who types @version.<para />
    /// retail: Proto_UI::SendAdminGetServerVersion
    /// </summary>
    public readonly record struct GameMessageGetServerVersion : IGameMessage<GameMessageGetServerVersion>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.GetServerVersion;

        public static GameMessageGroup Queue => GameMessageGroup.ControlQueue;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageGetServerVersion message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
