using System;

namespace ACE.Networking.Common.Messages.Structures
{
    /// <summary>
    /// The numbers that tell the updates of an object apart, one for each kind of update.
    /// Each update carries the numbers that it belongs to, so that one that arrives after a newer one can be told and dropped.<para />
    /// retail: PhysicsTimeStamp
    /// </summary>
    /// <param name="ServerControl">Goes up each time that the server, and not the object's own client, moves the object.</param>
    /// <param name="ForcePosition">Goes up each time that the server puts the object where it wants it.</param>
    /// <param name="Instance">Goes up each time that the object is created again under the same id.</param>
    public readonly record struct ObjectSequences(
        ushort Position,
        ushort Movement,
        ushort State,
        ushort Vector,
        ushort Teleport,
        ushort ServerControl,
        ushort ForcePosition,
        ushort Appearance,
        ushort Instance) : IMessageStructure<ObjectSequences>
    {
        public static int MinSize => 18;

        /// <summary>
        /// Whether a number is ahead of another. The numbers wrap around, so the one that is less than half their range ahead is the newer.<para />
        /// retail: CPhysicsObj::newer_event
        /// </summary>
        public static bool IsNewer(ushort current, ushort candidate)
        {
            if (Math.Abs(candidate - current) > 0x7FFF)
                return candidate < current;

            return current < candidate;
        }

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt16(Position);
            writer.WriteUInt16(Movement);
            writer.WriteUInt16(State);
            writer.WriteUInt16(Vector);
            writer.WriteUInt16(Teleport);
            writer.WriteUInt16(ServerControl);
            writer.WriteUInt16(ForcePosition);
            writer.WriteUInt16(Appearance);
            writer.WriteUInt16(Instance);
        }

        public static ObjectSequences Read(ref MessageReader reader)
        {
            var position = reader.ReadUInt16();
            var movement = reader.ReadUInt16();
            var state = reader.ReadUInt16();
            var vector = reader.ReadUInt16();
            var teleport = reader.ReadUInt16();
            var serverControl = reader.ReadUInt16();
            var forcePosition = reader.ReadUInt16();
            var appearance = reader.ReadUInt16();
            var instance = reader.ReadUInt16();

            return new ObjectSequences(position, movement, state, vector, teleport, serverControl, forcePosition, appearance, instance);
        }
    }
}
