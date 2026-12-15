using ACE.Networking.Common.Messages.Structures;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Where an object is now and how it moves from there: an update of position and a movement event in one message.<para />
    /// retail: SmartBox::UnpackPositionEvent, CPhysics::SetObjectMovement
    /// </summary>
    /// <param name="Position">The update of position, with the object's id.</param>
    /// <param name="MovementSequence">The number of this event among the object's movement events, so that one that arrives late isn't applied.</param>
    /// <param name="ServerControlSequence">The number of the last move that the server made for the object, as against those that the object's own client made.</param>
    /// <param name="IsAutonomous">Whether the motion is the object's own doing: for a player's character, that its client made it.</param>
    public readonly record struct GameMessagePositionAndMovement(
        GameMessageUpdatePosition Position,
        ushort MovementSequence,
        ushort ServerControlSequence,
        bool IsAutonomous,
        MovementData Movement) : IGameMessage<GameMessagePositionAndMovement>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.PositionAndMovement;

        public static GameMessageGroup Queue => GameMessageGroup.SmartboxQueue;

        public void Write(ref MessageWriter writer)
        {
            Position.Write(ref writer);
            writer.WriteUInt16(MovementSequence);
            writer.WriteUInt16(ServerControlSequence);
            writer.WriteByte((byte)(IsAutonomous ? 1 : 0));
            writer.Align();
            Movement.Write(ref writer);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessagePositionAndMovement message)
        {
            GameMessageUpdatePosition.TryRead(ref reader, out var position);

            var movementSequence = reader.ReadUInt16();
            var serverControlSequence = reader.ReadUInt16();
            var isAutonomous = reader.ReadByte() != 0;

            reader.Align();

            var movement = MovementData.Read(ref reader);

            message = new GameMessagePositionAndMovement(position, movementSequence, serverControlSequence, isAutonomous, movement);

            return !reader.Failed;
        }
    }
}
