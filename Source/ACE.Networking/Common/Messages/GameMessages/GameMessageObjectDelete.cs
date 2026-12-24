namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// An object is no longer in the world for the player.
    /// </summary>
    /// <param name="InstanceSequence">The number of the object's life: it goes up each time that the object is created again for the client.</param>
    public readonly record struct GameMessageObjectDelete(uint ObjectId, ushort InstanceSequence) : IGameMessage<GameMessageObjectDelete>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.ObjectDelete;

        public static GameMessageGroup Queue => GameMessageGroup.SmartboxQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt16(InstanceSequence);
            writer.Align();
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageObjectDelete message)
        {
            var objectId = reader.ReadUInt32();
            var instanceSequence = reader.ReadUInt16();

            reader.Align();

            message = new GameMessageObjectDelete(objectId, instanceSequence);

            return !reader.Failed;
        }
    }
}
