using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader.Entity
{
    public class ClothingBaseEffect : IUnpackable, IPackable
    {
        public List<CloObjectEffect> CloObjectEffects { get; set; } = new List<CloObjectEffect>();

        public void Unpack(BinaryReader reader)
        {
            CloObjectEffects.Unpack(reader);
        }

        public void Pack(BinaryWriter writer)
        {
            CloObjectEffects.Pack(writer);
        }
    }
}
