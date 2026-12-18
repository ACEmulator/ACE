using System.Numerics;

using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// What an object is doing: its stance, and either its motion as a whole or a move or a turn toward something.
    /// It comes in an object's creation and in each of its movement events.<para />
    /// <see cref="Type"/> says which of the fields are sent, and the others are zero here.<para />
    /// retail: MovementManager::unpack_movement
    /// </summary>
    public readonly record struct MovementData : IMessageStructure<MovementData>
    {
        public static int MinSize => 8;

        /// <summary>
        /// The usual one is <see cref="MovementType.Invalid"/>: the object's motion as a whole, in <see cref="State"/>.
        /// The others are a move to an object or a place, and a turn to an object or a heading.
        /// </summary>
        public MovementType Type { get; init; }

        /// <summary>
        /// Whether the object is gathering itself for a jump from a standstill.
        /// </summary>
        public bool StandingLongJump { get; init; }

        public MotionStance CurrentStyle { get; init; }

        /// <summary>
        /// The motion as a whole.
        /// </summary>
        public InterpretedMotionState State { get; init; }

        /// <summary>
        /// The object that this one is stuck to and moves with, or null. It is sent only with the motion as a whole.
        /// </summary>
        public uint? StickyObjectId { get; init; }

        /// <summary>
        /// The object moved or turned toward.
        /// </summary>
        public uint TargetId { get; init; }

        /// <summary>
        /// The place moved toward. For a move to an object it is where the object was.
        /// </summary>
        public uint TargetCell { get; init; }

        public Vector3 TargetOrigin { get; init; }

        /// <summary>
        /// How the move or the turn is to be made.
        /// </summary>
        public MovementParams Parameters { get; init; }

        public float DistanceToObject { get; init; }

        public float MinDistance { get; init; }

        public float FailDistance { get; init; }

        public float Speed { get; init; }

        public float WalkRunThreshold { get; init; }

        public float DesiredHeading { get; init; }

        public float RunRate { get; init; }

        /// <summary>
        /// For a turn to an object: the heading to turn to when the object isn't known. The parameters repeat it in <see cref="DesiredHeading"/>.
        /// </summary>
        public float TargetHeading { get; init; }

        /// <summary>
        /// The writer must be at a multiple of 4 bytes into its message.
        /// </summary>
        public void Write(ref MessageWriter writer)
        {
            var isSticky = Type == MovementType.Invalid && StickyObjectId != null;
            var flags = (isSticky ? MotionFlags.StickToObject : MotionFlags.None) | (StandingLongJump ? MotionFlags.StandingLongJump : MotionFlags.None);

            writer.WriteByte((byte)Type);
            writer.WriteByte((byte)flags);
            writer.WriteUInt16((ushort)CurrentStyle);

            switch (Type)
            {
                case MovementType.Invalid:
                    State.Write(ref writer);

                    if (isSticky)
                        writer.WriteUInt32(StickyObjectId.GetValueOrDefault());

                    break;

                case MovementType.MoveToObject:
                    writer.WriteUInt32(TargetId);
                    WriteMove(ref writer);
                    break;

                case MovementType.MoveToPosition:
                    WriteMove(ref writer);
                    break;

                case MovementType.TurnToObject:
                    writer.WriteUInt32(TargetId);
                    writer.WriteSingle(TargetHeading);
                    WriteTurn(ref writer);
                    break;

                case MovementType.TurnToHeading:
                    WriteTurn(ref writer);
                    break;
            }
        }

        /// <summary>
        /// The reader must be at a multiple of 4 bytes into its message. A type that is none of the five fails the reader.
        /// </summary>
        public static MovementData Read(ref MessageReader reader)
        {
            var type = (MovementType)reader.ReadByte();
            var flags = (MotionFlags)reader.ReadByte();

            var data = new MovementData
            {
                Type = type,
                StandingLongJump = (flags & MotionFlags.StandingLongJump) != 0,
                CurrentStyle = MotionItem.ReadStance(ref reader),
            };

            switch (type)
            {
                case MovementType.Invalid:
                    data = data with { State = InterpretedMotionState.Read(ref reader) };

                    if ((flags & MotionFlags.StickToObject) != 0)
                        data = data with { StickyObjectId = reader.ReadUInt32() };

                    return data;

                case MovementType.MoveToObject:
                    return ReadMove(ref reader, data with { TargetId = reader.ReadUInt32() });

                case MovementType.MoveToPosition:
                    return ReadMove(ref reader, data);

                case MovementType.TurnToObject:
                    data = data with { TargetId = reader.ReadUInt32() };

                    return ReadTurn(ref reader, data with { TargetHeading = reader.ReadSingle() });

                case MovementType.TurnToHeading:
                    return ReadTurn(ref reader, data);

                default:
                    reader.Fail();

                    return data;
            }
        }

        /// <summary>
        /// retail: Position::PackOrigin, MovementParameters::PackNet for a move
        /// </summary>
        private void WriteMove(ref MessageWriter writer)
        {
            writer.WriteUInt32(TargetCell);
            writer.WriteVector3(TargetOrigin);
            writer.WriteUInt32((uint)Parameters);
            writer.WriteSingle(DistanceToObject);
            writer.WriteSingle(MinDistance);
            writer.WriteSingle(FailDistance);
            writer.WriteSingle(Speed);
            writer.WriteSingle(WalkRunThreshold);
            writer.WriteSingle(DesiredHeading);
            writer.WriteSingle(RunRate);
        }

        private static MovementData ReadMove(ref MessageReader reader, MovementData data)
        {
            return data with
            {
                TargetCell = reader.ReadUInt32(),
                TargetOrigin = reader.ReadVector3(),
                Parameters = (MovementParams)reader.ReadUInt32(),
                DistanceToObject = reader.ReadSingle(),
                MinDistance = reader.ReadSingle(),
                FailDistance = reader.ReadSingle(),
                Speed = reader.ReadSingle(),
                WalkRunThreshold = reader.ReadSingle(),
                DesiredHeading = reader.ReadSingle(),
                RunRate = reader.ReadSingle(),
            };
        }

        /// <summary>
        /// retail: MovementParameters::PackNet for a turn
        /// </summary>
        private void WriteTurn(ref MessageWriter writer)
        {
            writer.WriteUInt32((uint)Parameters);
            writer.WriteSingle(Speed);
            writer.WriteSingle(DesiredHeading);
        }

        private static MovementData ReadTurn(ref MessageReader reader, MovementData data)
        {
            return data with
            {
                Parameters = (MovementParams)reader.ReadUInt32(),
                Speed = reader.ReadSingle(),
                DesiredHeading = reader.ReadSingle(),
            };
        }
    }
}
