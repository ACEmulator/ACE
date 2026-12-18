using System.Collections.Generic;
using System.IO;

using ACE.DatLoader.Entity;

namespace ACE.DatLoader.FileTypes
{
    /// <summary>
    /// These are client_portal.dat files starting with 0x17.
    /// A list of property values that a MaterialInstance lays over its RenderMaterial.
    /// A RenderMaterial also holds one, with an Id of 0, for its own properties.
    /// </summary>
    [DatFileType(DatFileType.MaterialModifier)]
    public class MaterialModifier : FileType
    {
        public List<MaterialProperty> Properties { get; set; } = new List<MaterialProperty>();

        public override void Unpack(BinaryReader reader)
        {
            Id = reader.ReadUInt32();

            Properties.Unpack(reader);
        }

        public override void Pack(BinaryWriter writer)
        {
            writer.Write(Id);

            Properties.Pack(writer);
        }
    }
}
