using System;
using System.IO;

namespace ACE.DatLoader
{
    public class DatDirectoryHeader : IUnpackable, IPackable
    {
        internal const int MaxEntries = 0x3D;

        internal const uint ObjectSize = ((sizeof(uint) * 0x3E) + sizeof(uint) + (DatFile.ObjectSize * MaxEntries));

        public uint[] Branches { get; set; } = new uint[0x3E];
        public uint EntryCount { get; set; }
        public DatFile[] Entries { get; set; }

        public void Unpack(BinaryReader reader)
        {
            for (int i = 0; i < Branches.Length; i++)
                Branches[i] = reader.ReadUInt32();

            EntryCount = reader.ReadUInt32();

            Entries = new DatFile[EntryCount];

            for (int i = 0; i < EntryCount; i++)
            {
                Entries[i] = new DatFile();
                Entries[i].Unpack(reader);
            }
        }

        public void Pack(BinaryWriter writer)
        {
            if (Entries.Length > MaxEntries)
                throw new InvalidOperationException($"A directory node holds at most {MaxEntries} entries.");

            for (int i = 0; i < Branches.Length; i++)
                writer.Write(Branches[i]);

            writer.Write((uint)Entries.Length);

            for (int i = 0; i < Entries.Length; i++)
                Entries[i].Pack(writer);

            // A node has a fixed size on disk. The unused entries are written as zeros.
            for (int i = Entries.Length; i < MaxEntries; i++)
                writer.Write(new byte[DatFile.ObjectSize]);
        }
    }
}
