using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader.Entity
{
    public class TexMerge : IUnpackable, IPackable
    {
        public uint BaseTexSize { get; set; }
        public List<TerrainAlphaMap> CornerTerrainMaps { get; set; } = new List<TerrainAlphaMap>();
        public List<TerrainAlphaMap> SideTerrainMaps { get; set; } = new List<TerrainAlphaMap>();
        public List<RoadAlphaMap> RoadMaps { get; set; } = new List<RoadAlphaMap>();
        public List<TMTerrainDesc> TerrainDesc { get; set; } = new List<TMTerrainDesc>();

        public void Unpack(BinaryReader reader)
        {
            BaseTexSize = reader.ReadUInt32();

            CornerTerrainMaps.Unpack(reader);
            SideTerrainMaps.Unpack(reader);
            RoadMaps.Unpack(reader);
            TerrainDesc.Unpack(reader);
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(BaseTexSize);

            CornerTerrainMaps.Pack(writer);
            SideTerrainMaps.Pack(writer);
            RoadMaps.Pack(writer);
            TerrainDesc.Pack(writer);
        }
    }
}
