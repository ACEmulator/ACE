using System.Numerics;

using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// Where an object is now.<para />
    /// A part of the orientation that is zero is not sent, and neither are a velocity or a placement that are null:
    /// the flags that tell the client what follows are made from the values.<para />
    /// retail: PositionPack::Pack, PositionPack::UnPack
    /// </summary>
    /// <param name="Velocity">In metres a second. Null for an object that is still.</param>
    /// <param name="Placement">How the object is placed. Null when it has none.</param>
    /// <param name="IsGrounded">Whether the object is standing on something.</param>
    /// <param name="InstanceSequence">The number of the object's life: it goes up each time that the object is created again for the client.</param>
    /// <param name="PositionSequence">The number of this update among the object's updates of position.</param>
    /// <param name="TeleportSequence">The number of the object's last teleport.</param>
    /// <param name="ForcePositionSequence">The number of the last time that the server put the object where it wanted it.</param>
    public readonly record struct GameMessageUpdatePosition(
        uint ObjectId,
        WorldPosition Position,
        Vector3? Velocity,
        Placement? Placement,
        bool IsGrounded,
        ushort InstanceSequence,
        ushort PositionSequence,
        ushort TeleportSequence,
        ushort ForcePositionSequence) : IGameMessage<GameMessageUpdatePosition>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.UpdatePosition;

        public static GameMessageGroup Queue => GameMessageGroup.SmartboxQueue;

        public void Write(ref MessageWriter writer)
        {
            var orientation = Position.Frame.Orientation;
            var flags = UpdatePositionFlag.None;

            if (Velocity != null)
                flags |= UpdatePositionFlag.Velocity;

            if (Placement != null)
                flags |= UpdatePositionFlag.Placement;

            if (IsGrounded)
                flags |= UpdatePositionFlag.Contact;

            if (orientation.W == 0)
                flags |= UpdatePositionFlag.ZeroQw;

            if (orientation.X == 0)
                flags |= UpdatePositionFlag.ZeroQx;

            if (orientation.Y == 0)
                flags |= UpdatePositionFlag.ZeroQy;

            if (orientation.Z == 0)
                flags |= UpdatePositionFlag.ZeroQz;

            writer.WriteUInt32(ObjectId);
            writer.WriteUInt32((uint)flags);
            writer.WriteUInt32(Position.Cell);
            writer.WriteVector3(Position.Frame.Origin);

            if (orientation.W != 0)
                writer.WriteSingle(orientation.W);

            if (orientation.X != 0)
                writer.WriteSingle(orientation.X);

            if (orientation.Y != 0)
                writer.WriteSingle(orientation.Y);

            if (orientation.Z != 0)
                writer.WriteSingle(orientation.Z);

            if (Velocity != null)
                writer.WriteVector3(Velocity.GetValueOrDefault());

            if (Placement != null)
                writer.WriteUInt32((uint)Placement.GetValueOrDefault());

            writer.WriteUInt16(InstanceSequence);
            writer.WriteUInt16(PositionSequence);
            writer.WriteUInt16(TeleportSequence);
            writer.WriteUInt16(ForcePositionSequence);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageUpdatePosition message)
        {
            var objectId = reader.ReadUInt32();
            var flags = (UpdatePositionFlag)reader.ReadUInt32();
            var cell = reader.ReadUInt32();
            var origin = reader.ReadVector3();

            var w = (flags & UpdatePositionFlag.ZeroQw) != 0 ? 0 : reader.ReadSingle();
            var x = (flags & UpdatePositionFlag.ZeroQx) != 0 ? 0 : reader.ReadSingle();
            var y = (flags & UpdatePositionFlag.ZeroQy) != 0 ? 0 : reader.ReadSingle();
            var z = (flags & UpdatePositionFlag.ZeroQz) != 0 ? 0 : reader.ReadSingle();

            var velocity = (flags & UpdatePositionFlag.Velocity) != 0 ? reader.ReadVector3() : (Vector3?)null;
            var placement = (flags & UpdatePositionFlag.Placement) != 0 ? (Placement)reader.ReadUInt32() : (Placement?)null;

            var instanceSequence = reader.ReadUInt16();
            var positionSequence = reader.ReadUInt16();
            var teleportSequence = reader.ReadUInt16();
            var forcePositionSequence = reader.ReadUInt16();

            var position = new WorldPosition(cell, origin, new Quaternion(x, y, z, w));
            var isGrounded = (flags & UpdatePositionFlag.Contact) != 0;

            message = new GameMessageUpdatePosition(objectId, position, velocity, placement, isGrounded, instanceSequence, positionSequence, teleportSequence, forcePositionSequence);

            return !reader.Failed;
        }
    }
}
