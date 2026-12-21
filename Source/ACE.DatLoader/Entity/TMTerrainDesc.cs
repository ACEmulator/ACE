using System.IO;

namespace ACE.DatLoader.Entity
{
    public class TMTerrainDesc : IUnpackable, IPackable
    {
        public uint TerrainType { get; set; }
        public TerrainTex TerrainTex { get; set; } = new TerrainTex();

        public void Unpack(BinaryReader reader)
        {
            TerrainType = reader.ReadUInt32();
            TerrainTex.Unpack(reader);
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(TerrainType);
            TerrainTex.Pack(writer);
        }
    }
}
