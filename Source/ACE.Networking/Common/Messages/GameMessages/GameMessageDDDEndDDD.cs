namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// The check of the dat files is over. The server says so, and the client says it back.
    /// </summary>
    public readonly record struct GameMessageDDDEndDDD : IGameMessage<GameMessageDDDEndDDD>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.DDD_EndDDD;

        public static GameMessageGroup Queue => GameMessageGroup.DatabaseQueue;

        public void Write(ref MessageWriter writer)
        {
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageDDDEndDDD message)
        {
            message = default;

            return !reader.Failed;
        }
    }
}
