using System.Collections.Generic;
using System.IO;
using System.Numerics;

using ACE.Entity.Enum;

namespace ACE.DatLoader.Entity
{
    public class MotionData : IUnpackable, IPackable
    {
        public byte Bitfield { get; set; }
        public MotionDataFlags Flags { get; set; }
        public List<AnimData> Anims { get; set; } = new List<AnimData>();
        public Vector3 Velocity { get; set; }
        public Vector3 Omega { get; set; }

        public void Unpack(BinaryReader reader)
        {
            var numAnims    = reader.ReadByte();
            Bitfield        = reader.ReadByte();
            Flags           = (MotionDataFlags)reader.ReadByte();
            reader.AlignBoundary();

            Anims.Unpack(reader, numAnims);

            if ((Flags & MotionDataFlags.HasVelocity) != 0)
                Velocity = reader.ReadVector3();

            if ((Flags & MotionDataFlags.HasOmega) != 0)
                Omega = reader.ReadVector3();
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write((byte)Anims.Count);
            writer.Write(Bitfield);
            writer.Write((byte)Flags);
            writer.AlignBoundary();

            Anims.PackItems(writer);

            if ((Flags & MotionDataFlags.HasVelocity) != 0)
                writer.WriteVector3(Velocity);

            if ((Flags & MotionDataFlags.HasOmega) != 0)
                writer.WriteVector3(Omega);
        }
    }
}
