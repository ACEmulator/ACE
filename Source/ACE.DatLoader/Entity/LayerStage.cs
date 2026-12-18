using System.IO;

namespace ACE.DatLoader.Entity
{
    /// <summary>
    /// A texture stage of a MaterialLayer.
    /// </summary>
    public class LayerStage : IUnpackable, IPackable
    {
        public string SamplerName { get; set; } = "";
        public uint TextureDID { get; set; }
        public uint SpecialTexture { get; set; }
        /// <summary>
        /// TexAddress in the client
        /// </summary>
        public byte AddressModeU { get; set; }
        public byte AddressModeV { get; set; }
        /// <summary>
        /// TexFilterMode in the client
        /// </summary>
        public byte MinFilterMode { get; set; }
        public byte MagFilterMode { get; set; }
        public byte MipFilterMode { get; set; }
        /// <summary>
        /// TextureOp in the client
        /// </summary>
        public byte FFColorOp { get; set; }
        public uint FFColorArg1 { get; set; }
        public uint FFColorArg2 { get; set; }
        public byte FFAlphaOp { get; set; }
        public uint FFAlphaArg1 { get; set; }
        public uint FFAlphaArg2 { get; set; }
        public uint FFTexCoordIndex { get; set; }
        public bool FFUseProjection { get; set; }

        public void Unpack(BinaryReader reader)
        {
            // This string has a Compressed UInt32 for its length, unlike the strings ReadPString reads.
            var samplerNameLength = reader.ReadCompressedUInt32();
            SamplerName = System.Text.Encoding.Default.GetString(reader.ReadBytes((int)samplerNameLength));

            TextureDID      = reader.ReadUInt32();
            SpecialTexture  = reader.ReadUInt32();

            AddressModeU    = reader.ReadByte();
            AddressModeV    = reader.ReadByte();
            MinFilterMode   = reader.ReadByte();
            MagFilterMode   = reader.ReadByte();
            MipFilterMode   = reader.ReadByte();

            FFColorOp       = reader.ReadByte();
            FFColorArg1     = reader.ReadUInt32();
            FFColorArg2     = reader.ReadUInt32();

            FFAlphaOp       = reader.ReadByte();
            FFAlphaArg1     = reader.ReadUInt32();
            FFAlphaArg2     = reader.ReadUInt32();

            FFTexCoordIndex = reader.ReadUInt32();
            FFUseProjection = reader.ReadBoolean();
        }

        public void Pack(BinaryWriter writer)
        {
            byte[] samplerName = System.Text.Encoding.Default.GetBytes(SamplerName);
            writer.WriteCompressedUInt32((uint)samplerName.Length);
            writer.Write(samplerName);

            writer.Write(TextureDID);
            writer.Write(SpecialTexture);

            writer.Write(AddressModeU);
            writer.Write(AddressModeV);
            writer.Write(MinFilterMode);
            writer.Write(MagFilterMode);
            writer.Write(MipFilterMode);

            writer.Write(FFColorOp);
            writer.Write(FFColorArg1);
            writer.Write(FFColorArg2);

            writer.Write(FFAlphaOp);
            writer.Write(FFAlphaArg1);
            writer.Write(FFAlphaArg2);

            writer.Write(FFTexCoordIndex);
            writer.Write(FFUseProjection);
        }
    }
}
