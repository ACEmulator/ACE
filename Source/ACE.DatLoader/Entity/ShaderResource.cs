using System.IO;

namespace ACE.DatLoader.Entity
{
    /// <summary>
    /// A compiled vertex and pixel shader of a MaterialLayer.
    /// No retail file holds one, so this follows the client's code and has not been checked against data.
    /// </summary>
    public class ShaderResource : IUnpackable, IPackable
    {
        /// <summary>
        /// ShaderVersionType in the client
        /// </summary>
        public uint Version { get; set; }
        public byte[] BinaryVertexShaderData { get; set; } = new byte[0];
        public byte[] BinaryPixelShaderData { get; set; } = new byte[0];

        public void Unpack(BinaryReader reader)
        {
            Version = reader.ReadUInt32();

            BinaryVertexShaderData = reader.ReadBytes((int)reader.ReadUInt32());
            BinaryPixelShaderData = reader.ReadBytes((int)reader.ReadUInt32());
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(Version);

            writer.Write((uint)BinaryVertexShaderData.Length);
            writer.Write(BinaryVertexShaderData);

            writer.Write((uint)BinaryPixelShaderData.Length);
            writer.Write(BinaryPixelShaderData);
        }
    }
}
