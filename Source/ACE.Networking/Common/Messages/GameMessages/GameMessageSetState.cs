using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// An object's physics state has changed: whether it collides, is hidden, is affected by gravity and so on.
    /// </summary>
    /// <param name="InstanceSequence">The number of the object's life: it goes up each time that the object is created again for the client.</param>
    /// <param name="StateSequence">The number of this change among the object's changes of state.</param>
    public readonly record struct GameMessageSetState(
        uint ObjectId,
        PhysicsState State,
        ushort InstanceSequence,
        ushort StateSequence) : IGameMessage<GameMessageSetState>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.SetState;

        public static GameMessageGroup Queue => GameMessageGroup.SmartboxQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)State);
            writer.WriteUInt16(InstanceSequence);
            writer.WriteUInt16(StateSequence);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageSetState message)
        {
            var objectId = reader.ReadUInt32();
            var state = (PhysicsState)reader.ReadUInt32();
            var instanceSequence = reader.ReadUInt16();
            var stateSequence = reader.ReadUInt16();

            message = new GameMessageSetState(objectId, state, instanceSequence, stateSequence);

            return !reader.Failed;
        }
    }
}
