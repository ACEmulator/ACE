namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// An object has left its place in the world: it was picked up.
    /// </summary>
    /// <param name="InstanceSequence">The number of the object's life: it goes up each time that the object is created again for the client.</param>
    /// <param name="PositionSequence">The number of this change among the object's changes of position.</param>
    public readonly record struct GameMessagePickupEvent(uint ObjectId, ushort InstanceSequence, ushort PositionSequence) : IGameMessage<GameMessagePickupEvent>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PickupEvent;

        public static GameMessageGroup Queue => GameMessageGroup.SmartboxQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt16(InstanceSequence);
            writer.WriteUInt16(PositionSequence);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePickupEvent message)
        {
            var objectId = reader.ReadUInt32();
            var instanceSequence = reader.ReadUInt16();
            var positionSequence = reader.ReadUInt16();

            message = new GameMessagePickupEvent(objectId, instanceSequence, positionSequence);

            return !reader.Failed;
        }
    }
}
