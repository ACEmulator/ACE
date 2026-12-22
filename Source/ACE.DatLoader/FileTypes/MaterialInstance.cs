using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader.FileTypes
{
    /// <summary>
    /// These are client_portal.dat files starting with 0x18.
    /// A RenderMaterial with the MaterialModifiers to lay over it.
    /// </summary>
    [DatFileType(DatFileType.MaterialInstance)]
    public class MaterialInstance : FileType
    {
        /// <summary>
        /// The RenderMaterial (0x16)
        /// </summary>
        public uint MaterialId { get; set; }
        public uint MaterialType { get; set; }
        /// <summary>
        /// The MaterialModifiers (0x17)
        /// </summary>
        public List<uint> ModifierRefs { get; set; } = new List<uint>();
        public bool AllowStencilShadows { get; set; }
        public bool WantDiscardGeometry { get; set; }

        public override void Unpack(BinaryReader reader)
        {
            Id = reader.ReadUInt32();

            MaterialId      = reader.ReadUInt32();
            MaterialType    = reader.ReadUInt32();

            ModifierRefs.Unpack(reader);

            AllowStencilShadows = reader.ReadBoolean();
            WantDiscardGeometry = reader.ReadBoolean();
        }

        public override void Pack(BinaryWriter writer)
        {
            writer.Write(Id);

            writer.Write(MaterialId);
            writer.Write(MaterialType);

            ModifierRefs.Pack(writer);

            writer.Write(AllowStencilShadows);
            writer.Write(WantDiscardGeometry);
        }
    }
}
