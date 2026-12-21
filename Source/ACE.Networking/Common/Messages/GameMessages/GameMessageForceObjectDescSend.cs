namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Asks the server to send an object's description again.
    /// </summary>
    public readonly record struct GameMessageForceObjectDescSend(uint ObjectId) : IGameMessage<GameMessageForceObjectDescSend>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.ForceObjectDescSend;

        public static GameMessageGroup Queue => GameMessageGroup.ControlQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageForceObjectDescSend message)
        {
            var objectId = reader.ReadUInt32();

            message = new GameMessageForceObjectDescSend(objectId);

            return !reader.Failed;
        }
    }
}
