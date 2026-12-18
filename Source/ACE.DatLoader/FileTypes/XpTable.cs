using System;
using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader.FileTypes
{
    /// <summary>
    /// Reads and stores the XP Tables from the client_portal.dat (file 0x0E000018).
    /// </summary>
    [DatFileType(DatFileType.XpTable)]
    public class XpTable : FileType
    {
        public const uint FILE_ID = 0x0E000018;

        public List<uint> AttributeXpList { get; set; } = new List<uint>();
        public List<uint> VitalXpList { get; set; } = new List<uint>();
        public List<uint> TrainedSkillXpList { get; set; } = new List<uint>();
        public List<uint> SpecializedSkillXpList { get; set; } = new List<uint>();

        /// <summary>
        /// The XP needed to reach each level
        /// </summary>
        public List<ulong> CharacterLevelXPList { get; set; } = new List<ulong>();

        /// <summary>
        /// Number of credits gifted at each level
        /// </summary>
        public List<uint> CharacterLevelSkillCreditList { get; set; } = new List<uint>();

        public override void Unpack(BinaryReader reader)
        {
            Id = reader.ReadUInt32();

            // The counts for each "Table" are at the top of the file.
            int attributeCount          = reader.ReadInt32();
            int vitalCount              = reader.ReadInt32();
            int trainedSkillCount       = reader.ReadInt32();
            int specializedSkillCount   = reader.ReadInt32();

            uint levelCount             = reader.ReadUInt32();

            for (int i = 0; i <= attributeCount; i++)
                AttributeXpList.Add(reader.ReadUInt32());

            for (int i = 0; i <= vitalCount; i++)
                VitalXpList.Add(reader.ReadUInt32());

            for (int i = 0; i <= trainedSkillCount; i++)
                TrainedSkillXpList.Add(reader.ReadUInt32());

            for (int i = 0; i <= specializedSkillCount; i++)
                SpecializedSkillXpList.Add(reader.ReadUInt32());

            for (int i = 0; i <= levelCount; i++)
                CharacterLevelXPList.Add(reader.ReadUInt64());

            for (int i = 0; i <= levelCount; i++)
                CharacterLevelSkillCreditList.Add(reader.ReadUInt32());
        }

        public override void Pack(BinaryWriter writer)
        {
            if (CharacterLevelSkillCreditList.Count != CharacterLevelXPList.Count)
                throw new InvalidOperationException("The level lists for experience and skill credits hold the same number of levels.");

            if (AttributeXpList.Count == 0 || VitalXpList.Count == 0 || TrainedSkillXpList.Count == 0 || SpecializedSkillXpList.Count == 0 || CharacterLevelXPList.Count == 0)
                throw new InvalidOperationException("Each list holds at least the value for 0.");

            writer.Write(Id);

            // Each list holds one more value than its count says: the value for 0.
            writer.Write(AttributeXpList.Count - 1);
            writer.Write(VitalXpList.Count - 1);
            writer.Write(TrainedSkillXpList.Count - 1);
            writer.Write(SpecializedSkillXpList.Count - 1);
            writer.Write((uint)(CharacterLevelXPList.Count - 1));

            foreach (var xp in AttributeXpList)
                writer.Write(xp);

            foreach (var xp in VitalXpList)
                writer.Write(xp);

            foreach (var xp in TrainedSkillXpList)
                writer.Write(xp);

            foreach (var xp in SpecializedSkillXpList)
                writer.Write(xp);

            foreach (var xp in CharacterLevelXPList)
                writer.Write(xp);

            foreach (var credits in CharacterLevelSkillCreditList)
                writer.Write(credits);
        }
    }
}
