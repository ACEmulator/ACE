namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// A stack has a new size, and so a new value.
    /// </summary>
    /// <param name="Sequence">The number of this update among the updates of the stack size.</param>
    public readonly record struct GameMessageSetStackSize(byte Sequence, uint ObjectId, uint StackSize, uint Value) : IGameMessage<GameMessageSetStackSize>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.SetStackSize;

        public static GameMessageGroup Queue => GameMessageGroup.UIQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteByte(Sequence);
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32(StackSize);
            writer.WriteUInt32(Value);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageSetStackSize message)
        {
            var sequence = reader.ReadByte();
            var objectId = reader.ReadUInt32();
            var stackSize = reader.ReadUInt32();
            var value = reader.ReadUInt32();

            message = new GameMessageSetStackSize(sequence, objectId, stackSize, value);

            return !reader.Failed;
        }
    }
}
