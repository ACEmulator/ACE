using System.Collections.Generic;
using System.IO;

using ACE.DatLoader.Entity;

namespace ACE.DatLoader.FileTypes
{
    /// <summary>
    /// These are client_portal.dat files starting with 0x16.
    /// How a surface is drawn: its properties and one MaterialLayer for each rendering pass.
    /// </summary>
    [DatFileType(DatFileType.RenderMaterial)]
    public class RenderMaterial : FileType
    {
        public MaterialModifier Properties { get; set; } = new MaterialModifier();
        public List<MaterialLayer> Layers { get; set; } = new List<MaterialLayer>();

        public override void Unpack(BinaryReader reader)
        {
            Id = reader.ReadUInt32();

            Properties.Unpack(reader);

            Layers.Unpack(reader);
        }

        public override void Pack(BinaryWriter writer)
        {
            writer.Write(Id);

            Properties.Pack(writer);

            Layers.Pack(writer);
        }
    }
}
