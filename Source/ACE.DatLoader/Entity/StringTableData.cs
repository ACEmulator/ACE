using System;
using System.IO;
using System.Collections.Generic;

namespace ACE.DatLoader.Entity
{
    public class StringTableData : IUnpackable, IPackable
    {
        public uint Id { get; set; }
        public List<string> VarNames { get; set; } = new List<string>();
        public List<string> Vars { get; set; } = new List<string>();
        public List<string> Strings { get; set; } = new List<string>();
        public List<uint> Comments { get; set; } = new List<uint>();

        public byte Unknown { get; set; }

        public void Unpack(BinaryReader reader)
        {
            Id = reader.ReadUInt32();

            var num_varnames = reader.ReadUInt16();
            for (uint i = 0; i < num_varnames; i++)
                VarNames.Add(reader.ReadUnicodeString());

            var num_vars = reader.ReadUInt16();
            for (uint i = 0; i < num_vars; i++)
                Vars.Add(reader.ReadUnicodeString());

            var num_strings = reader.ReadUInt32();
            for (uint i = 0; i < num_strings; i++)
                Strings.Add(reader.ReadUnicodeString());

            var num_comments = reader.ReadUInt32();
            for (uint i = 0; i < num_comments; i++)
                Comments.Add(reader.ReadUInt32());

            Unknown = reader.ReadByte();
        }

        public void Pack(BinaryWriter writer)
        {
            writer.Write(Id);

            writer.Write((ushort)VarNames.Count);
            foreach (var varName in VarNames)
                writer.WriteUnicodeString(varName);

            writer.Write((ushort)Vars.Count);
            foreach (var var in Vars)
                writer.WriteUnicodeString(var);

            writer.Write((uint)Strings.Count);
            foreach (var str in Strings)
                writer.WriteUnicodeString(str);

            writer.Write((uint)Comments.Count);
            foreach (var comment in Comments)
                writer.Write(comment);

            writer.Write(Unknown);
        }
    }
}
