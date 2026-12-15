using System;
using System.Numerics;

using ACE.Entity.Enum;
using ACE.Server.Network.Sequence;
using ACE.Server.Network.Structure;
using ACE.Server.Physics;
using ACE.Server.WorldObjects;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageUpdatePosition : GameMessage
    {
        [Obsolete("No longer set: the message writes the position without building a PositionPack.")]
        public PositionPack PositionPack;

        public GameMessageUpdatePosition(WorldObject worldObject, bool adminMove = false)
            : base(GameMessageOpcode.UpdatePosition, GameMessageGroup.SmartboxQueue, Build(worldObject, adminMove))
        {
        }

        private static byte[] Build(WorldObject worldObject, bool adminMove)
        {
            var writer = StartBuild(GameMessageOpcode.UpdatePosition);

            //Console.WriteLine($"Sending UpdatePosition for {worldObject.Name}");

            writer.WriteGuid(worldObject.Guid);

            // The rest is what a PositionPack and its writer produce: the same values, read in the same order, and the same bytes.
            // Writing them from here saves the pack, its Origin and a byte array for each of the four sequences on every position update.

            var location = worldObject.Location;
            var cell = location.Cell;
            var pos = location.Pos;
            var rotation = location.Rotation;
            var physicsObj = worldObject.PhysicsObj;
            var velocity = physicsObj != null ? physicsObj.Velocity : Vector3.Zero;
            var placement = worldObject.Placement;

            // note that this increments the object's position sequence
            var sequences = worldObject.Sequences;
            var instanceSequence = sequences.GetCurrentSequenceValue(SequenceType.ObjectInstance);
            var positionSequence = sequences.GetNextSequenceValue(SequenceType.ObjectPosition);
            var teleportSequence = adminMove ? sequences.GetNextSequenceValue(SequenceType.ObjectTeleport) : sequences.GetCurrentSequenceValue(SequenceType.ObjectTeleport);
            var forcePositionSequence = sequences.GetCurrentSequenceValue(SequenceType.ObjectForcePosition);

            var flags = PositionFlags.None;

            if (velocity != Vector3.Zero)
                flags |= PositionFlags.HasVelocity;

            if (placement != null)
                flags |= PositionFlags.HasPlacementID;

            if (physicsObj != null && (physicsObj.TransientState & TransientStateFlags.OnWalkable) != 0)
                flags |= PositionFlags.IsGrounded;

            if (rotation.W == 0.0f)
                flags |= PositionFlags.OrientationHasNoW;
            if (rotation.X == 0.0f)
                flags |= PositionFlags.OrientationHasNoX;
            if (rotation.Y == 0.0f)
                flags |= PositionFlags.OrientationHasNoY;
            if (rotation.Z == 0.0f)
                flags |= PositionFlags.OrientationHasNoZ;

            writer.Write((uint)flags);
            writer.Write(cell);
            writer.Write(pos);

            if ((flags & PositionFlags.OrientationHasNoW) == 0)
                writer.Write(rotation.W);
            if ((flags & PositionFlags.OrientationHasNoX) == 0)
                writer.Write(rotation.X);
            if ((flags & PositionFlags.OrientationHasNoY) == 0)
                writer.Write(rotation.Y);
            if ((flags & PositionFlags.OrientationHasNoZ) == 0)
                writer.Write(rotation.Z);

            if ((flags & PositionFlags.HasVelocity) != 0)
                writer.Write(velocity);

            if ((flags & PositionFlags.HasPlacementID) != 0)
                writer.Write((uint)placement.Value);

            writer.Write(instanceSequence);
            writer.Write(positionSequence);
            writer.Write(teleportSequence);
            writer.Write(forcePositionSequence);

            return FinishBuild(writer);
        }
    }
}
