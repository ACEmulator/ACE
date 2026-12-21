namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// The server's name and how full it is, which the server sends with the character list.
    /// </summary>
    /// <param name="MaxConnections">The most connections that the server allows, or -1 when it doesn't say.</param>
    public readonly record struct GameMessageServerName(int Connections, int MaxConnections, string Name) : IGameMessage<GameMessageServerName>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.ServerName;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteInt32(Connections);
            writer.WriteInt32(MaxConnections);
            writer.WriteString16(Name);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageServerName message)
        {
            var connections = reader.ReadInt32();
            var maxConnections = reader.ReadInt32();
            var name = reader.ReadString16();

            message = new GameMessageServerName(connections, maxConnections, name);

            return !reader.Failed;
        }
    }
}
