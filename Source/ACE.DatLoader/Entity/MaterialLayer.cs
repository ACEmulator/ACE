using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader.Entity
{
    /// <summary>
    /// One rendering pass of a RenderMaterial.
    /// </summary>
    public class MaterialLayer : IUnpackable, IPackable
    {
        public uint Options { get; set; }
        public uint TrueFlags { get; set; }
        public uint FalseFlags { get; set; }
        /// <summary>
        /// RenderPassType in the client
        /// </summary>
        public uint RenderPass { get; set; }
        public List<ShaderResource> ShaderResources { get; set; } = new List<ShaderResource>();
        public List<LayerStage> Stages { get; set; } = new List<LayerStage>();
        public List<LayerModifier> FFModifiers { get; set; } = new List<LayerModifier>();
        /// <summary>
        /// BlendMode in the client
        /// </summary>
        public byte SourceBlend { get; set; }
        public byte DestBlend { get; set; }
        /// <summary>
        /// BlendOpType in the client
        /// </summary>
        public byte BlendOp { get; set; }
        /// <summary>
        /// DepthTestMode in the client
        /// </summary>
        public byte DepthTest { get; set; }
        public bool DepthWrite { get; set; }
        /// <summary>
        /// CullModeType in the client
        /// </summary>
        public byte CullMode { get; set; }
        public bool AlphaTest { get; set; }
        public Waveform AlphaTestRef { get; set; } = new Waveform();
        public uint Diffuse { get; set; }
        public uint Specular { get; set; }
        public Waveform SpecularPower { get; set; } = new Waveform();
        public uint Dye { get; set; }

        public void Unpack(BinaryReader reader)
        {
            Options     = reader.ReadUInt32();
            TrueFlags   = reader.ReadUInt32();
            FalseFlags  = reader.ReadUInt32();
            RenderPass  = reader.ReadUInt32();

            ShaderResources.Unpack(reader);
            Stages.Unpack(reader);
            FFModifiers.Unpack(reader);

            SourceBlend = reader.ReadByte();
            DestBlend   = reader.ReadByte();
            BlendOp     = reader.ReadByte();
            DepthTest   = reader.ReadByte();
            DepthWrite  = reader.ReadBoolean();
            CullMode    = reader.ReadByte();
            AlphaTest   = reader.ReadBoolean();

            AlphaTestRef.Unpack(reader);
            Diffuse     = reader.ReadUInt32();
            Specular    = reader.ReadUInt32();
            SpecularPower.Unpack(reader);
            Dye         = reader.ReadUInt32();
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(Options);
            writer.Write(TrueFlags);
            writer.Write(FalseFlags);
            writer.Write(RenderPass);

            ShaderResources.Pack(writer);
            Stages.Pack(writer);
            FFModifiers.Pack(writer);

            writer.Write(SourceBlend);
            writer.Write(DestBlend);
            writer.Write(BlendOp);
            writer.Write(DepthTest);
            writer.Write(DepthWrite);
            writer.Write(CullMode);
            writer.Write(AlphaTest);

            AlphaTestRef.Pack(writer);
            writer.Write(Diffuse);
            writer.Write(Specular);
            SpecularPower.Pack(writer);
            writer.Write(Dye);
        }
    }
}
