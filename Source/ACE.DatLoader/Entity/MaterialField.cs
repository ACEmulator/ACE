using System.IO;

namespace ACE.DatLoader.Entity
{
    /// <summary>
    /// Where in a RenderMaterial a MaterialProperty's value goes.
    /// </summary>
    public class MaterialField : IUnpackable, IPackable
    {
        /// <summary>
        /// RMFieldType in the client
        /// </summary>
        public ushort FieldType { get; set; }
        /// <summary>
        /// RMDataType in the client, as MaterialProperty.DataType
        /// </summary>
        public ushort DataType { get; set; }
        public uint LayerIndex { get; set; }
        /// <summary>
        /// The texture coordinate, stage or modifier index, depending on FieldType
        /// </summary>
        public uint Index { get; set; }

        public void Unpack(BinaryReader reader)
        {
            FieldType   = reader.ReadUInt16();
            DataType    = reader.ReadUInt16();
            LayerIndex  = reader.ReadUInt32();
            Index       = reader.ReadUInt32();
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(FieldType);
            writer.Write(DataType);
            writer.Write(LayerIndex);
            writer.Write(Index);
        }
    }
}
