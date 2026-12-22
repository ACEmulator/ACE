using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader.Entity
{
    public class CloObjectEffect : IUnpackable, IPackable
    {
        public uint Index { get; set; }
        public uint ModelId { get; set; }
        public List<CloTextureEffect> CloTextureEffects { get; set; } = new List<CloTextureEffect>();

        public void Unpack(BinaryReader reader)
        {
            Index   = reader.ReadUInt32();
            ModelId = reader.ReadUInt32();

            CloTextureEffects.Unpack(reader);
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(Index);
            writer.Write(ModelId);

            CloTextureEffects.Pack(writer);
        }
    }
}
