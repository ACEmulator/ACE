using System.IO;

namespace ACE.DatLoader.Entity.AnimationHooks
{
    public class CreateParticleHook : AnimationHook
    {
        public uint EmitterInfoId { get; set; }
        public uint PartIndex { get; set; }
        public Frame Offset { get; set; } = new Frame();
        public uint EmitterId { get; set; }

        public override void Unpack(BinaryReader reader)
        {
            base.Unpack(reader);

            EmitterInfoId   = reader.ReadUInt32();
            PartIndex       = reader.ReadUInt32();
            Offset.Unpack(reader);
            EmitterId       = reader.ReadUInt32();
        }

        public override void Pack(BinaryWriter writer)
        {
            base.Pack(writer);

            writer.Write(EmitterInfoId);
            writer.Write(PartIndex);
            Offset.Pack(writer);
            writer.Write(EmitterId);
        }
    }
}
