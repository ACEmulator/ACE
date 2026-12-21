using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// What an object is now doing.<para />
    /// retail: CPhysics::SetObjectMovement
    /// </summary>
    /// <param name="InstanceSequence">The number of the object's life: it goes up each time that the object is created again for the client.</param>
    /// <param name="MovementSequence">The number of this event among the object's movement events, so that one that arrives late isn't applied.</param>
    /// <param name="ServerControlSequence">The number of the last move that the server made for the object, as against those that the object's own client made.</param>
    /// <param name="IsAutonomous">Whether the motion is the object's own doing: for a player's character, that its client made it.</param>
    public readonly record struct GameMessageMovementEvent(
        uint ObjectId,
        ushort InstanceSequence,
        ushort MovementSequence,
        ushort ServerControlSequence,
        bool IsAutonomous,
        MovementData Movement) : IGameMessage<GameMessageMovementEvent>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.MovementEvent;

        public static GameMessageGroup Queue => GameMessageGroup.SmartboxQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteUInt16(InstanceSequence);
            writer.WriteUInt16(MovementSequence);
            writer.WriteUInt16(ServerControlSequence);
            writer.WriteByte((byte)(IsAutonomous ? 1 : 0));
            writer.Align();

            Movement.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageMovementEvent message)
        {
            var objectId = reader.ReadUInt32();
            var instanceSequence = reader.ReadUInt16();
            var movementSequence = reader.ReadUInt16();
            var serverControlSequence = reader.ReadUInt16();
            var isAutonomous = reader.ReadByte() != 0;

            reader.Align();

            var movement = MovementData.Read(ref reader);

            message = new GameMessageMovementEvent(objectId, instanceSequence, movementSequence, serverControlSequence, isAutonomous, movement);

            return !reader.Failed;
        }
    }
}
