using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader.Entity
{
    public class NameFilterLanguageData : IUnpackable, IPackable
    {
        public uint MaximumSameCharactersInARow { get; set; }
        public uint MaximumVowelsInARow { get; set; } 
        public uint FirstNCharactersMustHaveAVowel { get; set; }
        public uint VowelContainingSubstringLength { get; set; }
        public string ExtraAllowedCharacters { get; set; }

        public List<string> CompoundLetterGroups { get; set; } = new List<string>();

        public void Unpack(BinaryReader reader)
        {
            MaximumSameCharactersInARow = reader.ReadUInt32();
            MaximumVowelsInARow = reader.ReadUInt32();
            FirstNCharactersMustHaveAVowel = reader.ReadUInt32();
            VowelContainingSubstringLength = reader.ReadUInt32();
            ExtraAllowedCharacters = reader.ReadUnicodeString();

            uint numLetterGroup = reader.ReadUInt32();
            for (uint i = 0; i < numLetterGroup; i++)
                CompoundLetterGroups.Add(reader.ReadUnicodeString());
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(MaximumSameCharactersInARow);
            writer.Write(MaximumVowelsInARow);
            writer.Write(FirstNCharactersMustHaveAVowel);
            writer.Write(VowelContainingSubstringLength);
            writer.WriteUnicodeString(ExtraAllowedCharacters);

            writer.Write((uint)CompoundLetterGroups.Count);
            foreach (var letterGroup in CompoundLetterGroups)
                writer.WriteUnicodeString(letterGroup);
        }
    }
}
