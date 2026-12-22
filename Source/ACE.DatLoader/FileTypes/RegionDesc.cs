using System.IO;

using ACE.DatLoader.Entity;

namespace ACE.DatLoader.FileTypes
{
    /// <summary>
    /// This is the client_portal.dat file starting with 0x13 -- There is only one of these, which is why REGION_ID is a constant.
    /// </summary>
    [DatFileType(DatFileType.Region)]
    public class RegionDesc : FileType
    {
        public const uint FILE_ID = 0x13000000;

        public uint RegionNumber { get; set; }
        public uint Version { get; set; }
        public string RegionName { get; set; }

        public LandDefs LandDefs { get; set; } = new LandDefs();
        public GameTime GameTime { get; set; } = new GameTime();

        public uint PartsMask { get; set; }

        public SkyDesc SkyInfo { get; set; } = new SkyDesc();
        public SoundDesc SoundInfo { get; set; } = new SoundDesc();
        public SceneDesc SceneInfo { get; set; } = new SceneDesc();
        public TerrainDesc TerrainInfo { get; set; } = new TerrainDesc();
        public RegionMisc RegionMisc { get; set; } = new RegionMisc();

        public override void Unpack(BinaryReader reader)
        {
            Id = reader.ReadUInt32();

            RegionNumber    = reader.ReadUInt32();
            Version         = reader.ReadUInt32();
            RegionName      = reader.ReadPString(); // "Dereth"
            reader.AlignBoundary();

            LandDefs.Unpack(reader);
            GameTime.Unpack(reader);

            PartsMask = reader.ReadUInt32();

            if ((PartsMask & 0x10) != 0)
                SkyInfo.Unpack(reader);

            if ((PartsMask & 0x01) != 0)
                SoundInfo.Unpack(reader);

            if ((PartsMask & 0x02) != 0)
                SceneInfo.Unpack(reader);

            TerrainInfo.Unpack(reader);

            if ((PartsMask & 0x0200) != 0)
                RegionMisc.Unpack(reader);
        }

        public override void Pack(BinaryWriter writer)
        {
            writer.Write(Id);

            writer.Write(RegionNumber);
            writer.Write(Version);
            writer.WritePString(RegionName);
            writer.AlignBoundary();

            LandDefs.Pack(writer);
            GameTime.Pack(writer);

            writer.Write(PartsMask);

            if ((PartsMask & 0x10) != 0)
                SkyInfo.Pack(writer);

            if ((PartsMask & 0x01) != 0)
                SoundInfo.Pack(writer);

            if ((PartsMask & 0x02) != 0)
                SceneInfo.Pack(writer);

            TerrainInfo.Pack(writer);

            if ((PartsMask & 0x0200) != 0)
                RegionMisc.Pack(writer);
        }
    }
}
