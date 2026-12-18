using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader.Entity
{
    public class HeritageGroupCG : IUnpackable, IPackable
    {
        public string Name { get; set; }
        public uint IconImage { get; set; }
        public uint SetupID { get; set; } // Basic character model
        public uint EnvironmentSetupID { get; set; } // This is the background environment during Character Creation
        public uint AttributeCredits { get; set; }
        public uint SkillCredits { get; set; }
        public List<int> PrimaryStartAreas { get; set; } = new List<int>();
        public List<int> SecondaryStartAreas { get; set; } = new List<int>();
        public List<SkillCG> Skills { get; set; } = new List<SkillCG>();
        public List<TemplateCG> Templates { get; set; } = new List<TemplateCG>();
        public Dictionary<int, SexCG> Genders { get; set; } = new Dictionary<int, SexCG>();
        public byte GendersBucketSizeIndex { get; set; }

        public void Unpack(BinaryReader reader)
        {
            Name                = reader.ReadString();
            IconImage           = reader.ReadUInt32();
            SetupID             = reader.ReadUInt32();
            EnvironmentSetupID  = reader.ReadUInt32();
            AttributeCredits    = reader.ReadUInt32();
            SkillCredits        = reader.ReadUInt32();

            PrimaryStartAreas.UnpackSmartArray(reader);
            SecondaryStartAreas.UnpackSmartArray(reader);
            Skills.UnpackSmartArray(reader);
            Templates.UnpackSmartArray(reader);
            GendersBucketSizeIndex = reader.ReadByte();
            Genders.UnpackSmartArray(reader);
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(Name);
            writer.Write(IconImage);
            writer.Write(SetupID);
            writer.Write(EnvironmentSetupID);
            writer.Write(AttributeCredits);
            writer.Write(SkillCredits);

            PrimaryStartAreas.PackSmartArray(writer);
            SecondaryStartAreas.PackSmartArray(writer);
            Skills.PackSmartArray(writer);
            Templates.PackSmartArray(writer);
            writer.Write(GendersBucketSizeIndex);
            Genders.PackSmartArray(writer);
        }
    }
}
