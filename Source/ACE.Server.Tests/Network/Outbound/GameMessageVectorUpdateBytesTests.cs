using System;
using System.Numerics;
using ACE.Server.Network.Sequence;
using ACE.Server.Network.Structure;
using ACE.Server.WorldObjects;

namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessageVectorUpdateBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.VectorUpdate, Writer =>
                {
                    // object guid
                    // velocity - Vector3
                    // omega - Vector3
                    // instance sequence - ushort
                    // vector sequence - ushort
                    var velocity = worldObject.PhysicsObj?.Velocity ?? Vector3.Zero;
                    var omega = worldObject.PhysicsObj?.Omega ?? Vector3.Zero;
                    Writer.WriteGuid(worldObject.Guid);
                    Writer.Write(velocity);
                    Writer.Write(omega);
                    Writer.Write(worldObject.Sequences.GetCurrentSequence(SequenceType.ObjectInstance));
                    Writer.Write(worldObject.Sequences.GetNextSequence(SequenceType.ObjectVector));
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                return new GameMessageVectorUpdate(worldObject);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
