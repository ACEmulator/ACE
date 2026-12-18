namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Asks the server for a dat file that the client lacks.
    /// </summary>
    public readonly record struct GameMessageDDDRequestDataMessage(uint ResourceType, uint DataId) : IGameMessage<GameMessageDDDRequestDataMessage>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.DDD_RequestDataMessage;

        public static GameMessageGroup Queue => GameMessageGroup.DatabaseQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ResourceType);
            writer.WriteUInt32(DataId);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageDDDRequestDataMessage message)
        {
            var resourceType = reader.ReadUInt32();
            var dataId = reader.ReadUInt32();

            message = new GameMessageDDDRequestDataMessage(resourceType, dataId);

            return !reader.Failed;
        }
    }
}
