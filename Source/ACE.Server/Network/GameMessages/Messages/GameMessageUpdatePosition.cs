using System;
using System.Numerics;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Server.Network.Sequence;
using ACE.Server.Network.Structure;
using ACE.Physics.Common;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageUpdatePosition;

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
            //Console.WriteLine($"Sending UpdatePosition for {worldObject.Name}");

            var location = worldObject.Location;
            var physicsObj = worldObject.PhysicsObj;
            var velocity = physicsObj != null ? physicsObj.Velocity : Vector3.Zero;
            var placement = worldObject.Placement;

            // note that this increments the object's position sequence
            var sequences = worldObject.Sequences;
            var instanceSequence = sequences.GetCurrentSequenceValue(SequenceType.ObjectInstance);
            var positionSequence = sequences.GetNextSequenceValue(SequenceType.ObjectPosition);
            var teleportSequence = adminMove ? sequences.GetNextSequenceValue(SequenceType.ObjectTeleport) : sequences.GetCurrentSequenceValue(SequenceType.ObjectTeleport);
            var forcePositionSequence = sequences.GetCurrentSequenceValue(SequenceType.ObjectForcePosition);

            // The definition makes the flags: it leaves out each part of the rotation that is zero, a velocity that is null and a placement that is null
            return BuildMessage(new Definition(
                worldObject.Guid.Full,
                new WorldPosition(location.Cell, location.Pos, location.Rotation),
                velocity != Vector3.Zero ? velocity : null,
                placement,
                physicsObj != null && (physicsObj.TransientState & TransientStateFlags.OnWalkable) != 0,
                instanceSequence,
                positionSequence,
                teleportSequence,
                forcePositionSequence));
        }
    }
}
