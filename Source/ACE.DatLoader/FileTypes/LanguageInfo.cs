using System.Collections.Generic;
using System.IO;

namespace ACE.DatLoader.FileTypes
{
    /// <summary>
    /// This is in client_local_English.dat with the ID of 0x41000000.
    /// 
    /// Contains some very basic language and formatting rules.
    /// </summary>
    [DatFileType(DatFileType.StringState)]
    public class LanguageInfo : FileType
    {
        public const uint FILE_ID = 0x41000000;

        public int Version { get; set; }
        public short Base { get; set; }
        public short NumDecimalDigits { get; set; }
        public bool LeadingZero { get; set; }

        public short GroupingSize { get; set; }
        public List<char> Numerals { get; set; }
        public List<char> DecimalSeperator { get; set; }
        public List<char> GroupingSeperator { get; set; }
        public List<char> NegativeNumberFormat { get; set; }
        public bool IsZeroSingular { get; set; }
        public bool IsOneSingular { get; set; }
        public bool IsNegativeOneSingular { get; set; }
        public bool IsTwoOrMoreSingular { get; set; }
        public bool IsNegativeTwoOrLessSingular { get; set; }

        public List<char> TreasurePrefixLetters { get; set; }
        public List<char> TreasureMiddleLetters { get; set; }
        public List<char> TreasureSuffixLetters { get; set; }
        public List<char> MalePlayerLetters { get; set; }
        public List<char> FemalePlayerLetters { get; set; }
        public uint ImeEnabledSetting { get; set; }

        public uint SymbolColor { get; set; }
        public uint SymbolColorText { get; set; }
        public uint SymbolHeight { get; set; }
        public uint SymbolTranslucence { get; set; }
        public uint SymbolPlacement { get; set; }
        public uint CandColorBase { get; set; }
        public uint CandColorBorder { get; set; }
        public uint CandColorText { get; set; }
        public uint CompColorInput { get; set; }
        public uint CompColorTargetConv { get; set; }
        public uint CompColorConverted { get; set; }
        public uint CompColorTargetNotConv { get; set; }
        public uint CompColorInputErr { get; set; }
        public uint CompTranslucence { get; set; }
        public uint CompColorText { get; set; }
        public uint OtherIME { get; set; }

        public int WordWrapOnSpace { get; set; }
        public List<char> AdditionalSettings { get; set; }
        public uint AdditionalFlags { get; set; }

        public override void Unpack(BinaryReader reader)
        {
            Version = reader.ReadInt32();
            Base = reader.ReadInt16();
            NumDecimalDigits = reader.ReadInt16();
            LeadingZero = reader.ReadBoolean();

            GroupingSize = reader.ReadInt16();
            Numerals = UnpackList(reader);
            DecimalSeperator = UnpackList(reader);
            GroupingSeperator = UnpackList(reader);
            NegativeNumberFormat = UnpackList(reader);
            IsZeroSingular = reader.ReadBoolean();
            IsOneSingular = reader.ReadBoolean();
            IsNegativeOneSingular = reader.ReadBoolean();
            IsTwoOrMoreSingular = reader.ReadBoolean();
            IsNegativeTwoOrLessSingular = reader.ReadBoolean();
            reader.AlignBoundary();

            TreasurePrefixLetters = UnpackList(reader);
            TreasureMiddleLetters = UnpackList(reader);
            TreasureSuffixLetters = UnpackList(reader);
            MalePlayerLetters = UnpackList(reader);
            FemalePlayerLetters = UnpackList(reader);
            ImeEnabledSetting = reader.ReadUInt32();

            SymbolColor = reader.ReadUInt32();
            SymbolColorText = reader.ReadUInt32();
            SymbolHeight = reader.ReadUInt32();
            SymbolTranslucence = reader.ReadUInt32();
            SymbolPlacement = reader.ReadUInt32();
            CandColorBase = reader.ReadUInt32();
            CandColorBorder = reader.ReadUInt32();
            CandColorText = reader.ReadUInt32();
            CompColorInput = reader.ReadUInt32();
            CompColorTargetConv = reader.ReadUInt32();
            CompColorConverted = reader.ReadUInt32();
            CompColorTargetNotConv = reader.ReadUInt32();
            CompColorInputErr = reader.ReadUInt32();
            CompTranslucence = reader.ReadUInt32();
            CompColorText = reader.ReadUInt32();
            OtherIME = reader.ReadUInt32();

            WordWrapOnSpace = reader.ReadInt32();
            AdditionalSettings = UnpackList(reader);
            AdditionalFlags = reader.ReadUInt32();
        }

        public override void Pack(BinaryWriter writer)
        {
            writer.Write(Version);
            writer.Write(Base);
            writer.Write(NumDecimalDigits);
            writer.Write(LeadingZero);

            writer.Write(GroupingSize);
            PackList(writer, Numerals);
            PackList(writer, DecimalSeperator);
            PackList(writer, GroupingSeperator);
            PackList(writer, NegativeNumberFormat);
            writer.Write(IsZeroSingular);
            writer.Write(IsOneSingular);
            writer.Write(IsNegativeOneSingular);
            writer.Write(IsTwoOrMoreSingular);
            writer.Write(IsNegativeTwoOrLessSingular);
            writer.AlignBoundary();

            PackList(writer, TreasurePrefixLetters);
            PackList(writer, TreasureMiddleLetters);
            PackList(writer, TreasureSuffixLetters);
            PackList(writer, MalePlayerLetters);
            PackList(writer, FemalePlayerLetters);
            writer.Write(ImeEnabledSetting);

            writer.Write(SymbolColor);
            writer.Write(SymbolColorText);
            writer.Write(SymbolHeight);
            writer.Write(SymbolTranslucence);
            writer.Write(SymbolPlacement);
            writer.Write(CandColorBase);
            writer.Write(CandColorBorder);
            writer.Write(CandColorText);
            writer.Write(CompColorInput);
            writer.Write(CompColorTargetConv);
            writer.Write(CompColorConverted);
            writer.Write(CompColorTargetNotConv);
            writer.Write(CompColorInputErr);
            writer.Write(CompTranslucence);
            writer.Write(CompColorText);
            writer.Write(OtherIME);

            writer.Write(WordWrapOnSpace);
            PackList(writer, AdditionalSettings);
            writer.Write(AdditionalFlags);
        }

        private void PackList(BinaryWriter writer, List<char> l)
        {
            writer.Write((byte)l.Count);

            foreach (var c in l)
                writer.Write((ushort)c);
        }

        // just a little helper function...
        private List<char> UnpackList(BinaryReader reader)
        {
            List<char> l = new List<char>();

            byte numElements = reader.ReadByte();
            for (int i = 0; i < numElements; i++)
            {
                ushort c = reader.ReadUInt16();
                l.Add((char)c);
            }

            return l;
        }
    }
}
