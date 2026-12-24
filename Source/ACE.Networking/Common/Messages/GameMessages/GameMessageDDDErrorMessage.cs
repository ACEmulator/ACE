namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// The server could not send a dat file that the client asked for.
    /// </summary>
    public readonly record struct GameMessageDDDErrorMessage(uint ResourceType, uint DataId, uint Error) : IGameMessage<GameMessageDDDErrorMessage>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.DDD_ErrorMessage;

        public static GameMessageGroup Queue => GameMessageGroup.DatabaseQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ResourceType);
            writer.WriteUInt32(DataId);
            writer.WriteUInt32(Error);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageDDDErrorMessage message)
        {
            var resourceType = reader.ReadUInt32();
            var dataId = reader.ReadUInt32();
            var error = reader.ReadUInt32();

            message = new GameMessageDDDErrorMessage(resourceType, dataId, error);

            return !reader.Failed;
        }
    }
}
