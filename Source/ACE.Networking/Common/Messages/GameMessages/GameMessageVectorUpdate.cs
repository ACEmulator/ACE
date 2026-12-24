using System.Numerics;

namespace ACE.Networking.Common.Messages.GameMessages
{
    /// <summary>
    /// An object's velocity and spin, as for a jump or a missile.
    /// </summary>
    /// <param name="Velocity">In metres a second.</param>
    /// <param name="Omega">The spin, in radians a second around each axis.</param>
    /// <param name="InstanceSequence">The number of the object's life: it goes up each time that the object is created again for the client.</param>
    /// <param name="VectorSequence">The number of this update among the object's updates of this kind.</param>
    public readonly record struct GameMessageVectorUpdate(
        uint ObjectId,
        Vector3 Velocity,
        Vector3 Omega,
        ushort InstanceSequence,
        ushort VectorSequence) : IGameMessage<GameMessageVectorUpdate>
    {
        public static GameMessageOpcode Opcode => GameMessageOpcode.VectorUpdate;

        public static GameMessageGroup Queue => GameMessageGroup.SmartboxQueue;

        public void Write(ref MessageWriter writer)
        {
            writer.WriteUInt32(ObjectId);
            writer.WriteVector3(Velocity);
            writer.WriteVector3(Omega);
            writer.WriteUInt16(InstanceSequence);
            writer.WriteUInt16(VectorSequence);
        }

        public static bool TryRead(ref MessageReader reader, out GameMessageVectorUpdate message)
        {
            var objectId = reader.ReadUInt32();
            var velocity = reader.ReadVector3();
            var omega = reader.ReadVector3();
            var instanceSequence = reader.ReadUInt16();
            var vectorSequence = reader.ReadUInt16();

            message = new GameMessageVectorUpdate(objectId, velocity, omega, instanceSequence, vectorSequence);

            return !reader.Failed;
        }
    }
}
