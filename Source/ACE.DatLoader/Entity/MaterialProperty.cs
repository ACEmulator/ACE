using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader.Entity
{
    public class MaterialProperty : IUnpackable, IPackable
    {
        public uint NameId { get; set; }
        /// <summary>
        /// RMDataType in the client: 0x3E8 waveform, 0x7D0 color, 0xBB8 texture, 0xFA0 bool
        /// </summary>
        public ushort DataType { get; set; }
        /// <summary>
        /// The value as the file holds it. In the retail files a color is 4 floats and a bool is 4 bytes.
        /// </summary>
        public byte[] Data { get; set; } = new byte[0];
        public bool IsShaderConstant { get; set; }
        public List<MaterialField> Fields { get; set; } = new List<MaterialField>();

        public void Unpack(BinaryReader reader)
        {
            NameId      = reader.ReadUInt32();
            DataType    = reader.ReadUInt16();

            var dataLength = reader.ReadUInt32();
            Data = reader.ReadBytes((int)dataLength);

            var numFields = reader.ReadUInt32();
            IsShaderConstant = reader.ReadBoolean();
            Fields.Unpack(reader, numFields);
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(NameId);
            writer.Write(DataType);

            writer.Write((uint)Data.Length);
            writer.Write(Data);

            writer.Write((uint)Fields.Count);
            writer.Write(IsShaderConstant);
            Fields.PackItems(writer);
        }
    }
}
