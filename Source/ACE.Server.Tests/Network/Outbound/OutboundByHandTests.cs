using System;
using System.Numerics;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using ACE.Entity;
using ACE.Entity.Enum;
using ACE.Entity.Enum.Properties;
using ACE.Physics.Common;
using ACE.Server.Network;
using ACE.Server.Network.GameEvent;
using ACE.Server.Network.GameMessages;
using ACE.Server.Network.GameMessages.Messages;
using ACE.Server.Network.Sequence;
using ACE.Server.Network.Structure;
using ACE.Server.WorldObjects;

namespace ACE.Server.Tests.Network.Outbound
{
    /// <summary>
    /// As the generated tests beside this file, for the classes whose old statements were not a constructor's plain run of writes,
    /// or which the tests can reach only by their names.
    /// </summary>
    [TestClass]
    public class OutboundByHandTests
    {
        [TestMethod]
        public void Sound_TheSameBytesAsBefore()
        {
            var guid = new ObjectGuid(0x80001234);
            var soundId = Sound.HitFlesh1;
            var volume = 0.75f;

            var expected = OutboundBytes.Message(GameMessageOpcode.Sound, writer =>
            {
                writer.WriteGuid(guid);
                writer.Write((uint)soundId);
                writer.Write(volume);
            });

            OutboundBytes.Same(expected, new GameMessageSound(guid, soundId, volume));
        }

        [TestMethod]
        public void Script_TheSameBytesAsBefore()
        {
            var guid = new ObjectGuid(0x80001234);
            var scriptId = PlayScript.PortalEntry;
            var speed = 1.5f;

            var expected = OutboundBytes.Message(GameMessageOpcode.PlayEffect, writer =>
            {
                writer.WriteGuid(guid);
                writer.Write((uint)scriptId);
                writer.Write(speed);
            });

            OutboundBytes.Same(expected, new GameMessageScript(guid, scriptId, speed));
        }

        [TestMethod]
        [DataRow(false, false, false, 1f, 0f, 0f, 0f)]      // no physics object, not turned
        [DataRow(true, true, true, 0.5f, 0.5f, -0.5f, 0.5f)] // moving on the ground, every part of the rotation
        [DataRow(true, false, false, 0f, 0f, 0f, 1f)]       // a physics object that is still and in the air, no W
        [DataRow(true, true, false, 0.7071068f, 0f, 0.7071068f, 0f)]
        public void UpdatePosition_TheSameBytesAsBefore(bool hasPhysics, bool moving, bool adminMove, float w, float x, float y, float z)
        {
            WorldObject NewWorldObject()
            {
                var worldObject = OutboundBytes.NewObject<GenericObject>(0x80002000u);

                // the first case has a placement, the others none
                if (hasPhysics)
                    worldObject.Biota.PropertiesInt.Remove(PropertyInt.Placement);

                OutboundBytes.Place(worldObject, new Position(0xA9B40021, new Vector3(84.5f, 7.25f, 94.005f), new Quaternion(x, y, z, w)));

                if (hasPhysics)
                    OutboundBytes.GivePhysics(worldObject, moving ? new Vector3(1.5f, -2f, 0.25f) : Vector3.Zero, moving ? TransientStateFlags.OnWalkable | TransientStateFlags.Contact : TransientStateFlags.Active);

                // sequences that are not at their start
                for (var i = 0; i < 3; i++)
                    worldObject.Sequences.GetNextSequenceValue(SequenceType.ObjectPosition);

                worldObject.Sequences.GetNextSequenceValue(SequenceType.ObjectTeleport);

                return worldObject;
            }

            var expected = OutboundBytes.Message(GameMessageOpcode.UpdatePosition, writer =>
            {
                var worldObject = NewWorldObject();

                writer.WriteGuid(worldObject.Guid);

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
            });

            // the least that every case has: the header, the id, the flags, the cell, the place and the four sequences
            Assert.IsTrue(expected.Length >= 4 + 4 + 4 + 4 + 12 + 8);

            OutboundBytes.Same(expected, new GameMessageUpdatePosition(NewWorldObject(), adminMove));
        }

        [TestMethod]
        public void PrivateUpdatePosition_TheSameBytesAsBefore()
        {
            var positionType = PositionType.Sanctuary;
            var pos = new Position(0xA9B40021, new Vector3(84.5f, 7.25f, 94.005f), new Quaternion(0.5f, 0.5f, -0.5f, 0.5f));

            var expected = OutboundBytes.Message(GameMessageOpcode.PrivateUpdatePosition, Writer =>
            {
                var worldObject = OutboundBytes.NewObject<GenericObject>(0x80002000u);

                Writer.Write(worldObject.Sequences.GetNextSequence(SequenceType.UpdatePosition, positionType));
                Writer.Write((uint)positionType);
                pos.Serialize(Writer);
            });

            OutboundBytes.Same(expected, new GameMessagePrivateUpdatePosition(OutboundBytes.NewObject<GenericObject>(0x80002000u), positionType, pos));
        }

        [TestMethod]
        public void PublicUpdatePosition_TheSameBytesAsBefore()
        {
            var positionType = PositionType.LastOutsideDeath;
            var pos = new Position(0x7D640013, new Vector3(1.5f, 190.25f, -0.005f), new Quaternion(0f, 0f, 0.7071068f, 0.7071068f));

            var expected = OutboundBytes.Message(GameMessageOpcode.PublicUpdatePosition, Writer =>
            {
                var worldObject = OutboundBytes.NewObject<GenericObject>(0x80002000u);

                Writer.Write(worldObject.Sequences.GetNextSequence(SequenceType.UpdatePosition, positionType));
                Writer.WriteGuid(worldObject.Guid);
                Writer.Write((uint)positionType);
                pos.Serialize(Writer);
            });

            OutboundBytes.Same(expected, new GameMessagePublicUpdatePosition(OutboundBytes.NewObject<GenericObject>(0x80002000u), positionType, pos));
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void AccountBanned_TheSameBytesAsBefore(bool withReason)
        {
            var BanExpiration = DateTime.UtcNow.AddDays(3.5);
            var Reason = withReason ? "Being a nuisance \u00FC" : null;

            // The message holds the seconds that are left, so the two differ when a second ends between them: then once more
            for (var attempt = 0; ; attempt++)
            {
                var expected = OutboundBytes.Message(GameMessageOpcode.AccountBanned, Writer =>
                {
                    var tsBanExpiration = BanExpiration - DateTime.UtcNow;

                    Writer.Write((uint)tsBanExpiration.TotalSeconds);

                    if (Reason != null)
                        Writer.WriteString16L(Reason);
                });

                var actual = new GameMessageAccountBanned(BanExpiration, Reason);

                if (attempt < 3 && Convert.ToHexString(expected) != Convert.ToHexString(actual.Data.ToArray()))
                    continue;

                OutboundBytes.Same(expected, actual);

                break;
            }
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void AllegianceLoginNotification_TheSameBytesAsBefore(bool isLoggedIn)
        {
            var playerGuid = 0x50000ABCu;

            var expected = OutboundBytes.Event(OutboundBytes.NewSession(), GameEventType.AllegianceLoginNotification, Writer =>
            {
                Writer.Write(playerGuid);
                Writer.Write(Convert.ToUInt32(isLoggedIn));
            });

            OutboundBytes.Same(expected, NewInternal("ACE.Server.Network.GameEvent.Events.GameEventAllegianceLoginNotification", OutboundBytes.NewSession(), playerGuid, isLoggedIn));
        }

        [TestMethod]
        public void PortalStorm_TheSameBytesAsBefore()
        {
            var expected = OutboundBytes.Event(OutboundBytes.NewSession(), GameEventType.MiscPortalStorm, Writer => { });

            OutboundBytes.Same(expected, NewInternal("ACE.Server.Network.GameEvent.Events.GameEventPortalStorm", OutboundBytes.NewSession()));
        }

        [TestMethod]
        public void PortalStormSubsided_TheSameBytesAsBefore()
        {
            var expected = OutboundBytes.Event(OutboundBytes.NewSession(), GameEventType.MiscPortalstormSubsided, Writer => { });

            OutboundBytes.Same(expected, NewInternal("ACE.Server.Network.GameEvent.Events.GameEventPortalStormSubsided", OutboundBytes.NewSession()));
        }

        /// <summary>
        /// A message whose class is internal to the server.
        /// </summary>
        private static GameMessage NewInternal(string typeName, params object[] arguments)
        {
            var type = typeof(Session).Assembly.GetType(typeName, throwOnError: true);

            return (GameMessage)Activator.CreateInstance(type, arguments);
        }
    }
}
