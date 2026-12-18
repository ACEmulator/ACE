using System;
using System.Collections.Generic;
using System.IO;

using ACE.DatLoader.FileTypes;

namespace ACE.DatLoader
{
    /// <summary>
    /// Writes a new dat file that DatDatabase reads: the header block, each file as a chain of blocks, the directory tree and one free block.
    /// Add the files, then Dispose (or Finish) writes the directory and the header.
    /// </summary>
    public sealed class DatDatabaseWriter : IDisposable
    {
        private const uint HeaderBlockSize = 0x400;
        private const uint TransactionOffset = 0x100;
        private const uint HeaderOffset = 0x140;

        private const uint FileTypeMagic = 0x5442; // "BT"

        /// <summary>
        /// The first 4 bytes of a block hold the offset of the chain's next block. In a free block this bit is set too.
        /// </summary>
        private const uint FreeBlockFlag = 0x80000000;

        private readonly FileStream stream;
        private readonly DatDatabaseHeader header;
        private readonly uint blockSize;

        private readonly SortedDictionary<uint, DatFile> files = new SortedDictionary<uint, DatFile>();

        private bool finished;

        /// <summary>
        /// The header gives the block size, the data set and the versions. The offsets, the sizes and the free list in it are ignored.
        /// </summary>
        public DatDatabaseWriter(string filePath, DatDatabaseHeader header)
        {
            if (header.BlockSize <= 4 || header.BlockSize % 4 != 0)
                throw new ArgumentException("The block size must be a multiple of 4 and larger than 4.", nameof(header));

            this.header = header;
            blockSize = header.BlockSize;

            stream = new FileStream(filePath, FileMode.Create, FileAccess.Write);
            stream.Write(new byte[HeaderBlockSize], 0, (int)HeaderBlockSize);
        }

        /// <summary>
        /// Adds a file. The entry gives the id, the flags, the date and the iteration. Its offset and size are ignored.
        /// </summary>
        public void Add(DatFile entry, byte[] data)
        {
            if (finished)
                throw new InvalidOperationException("The dat file has been finished.");

            if (files.ContainsKey(entry.ObjectId))
                throw new ArgumentException($"The dat file already holds {entry.ObjectId:X8}.", nameof(entry));

            files.Add(entry.ObjectId, new DatFile
            {
                BitFlags = entry.BitFlags,
                ObjectId = entry.ObjectId,
                FileOffset = WriteChain(data),
                FileSize = (uint)data.Length,
                Date = entry.Date,
                Iteration = entry.Iteration,
            });
        }

        /// <summary>
        /// Packs a file and adds it. The entry gives the id, the flags, the date and the iteration.
        /// </summary>
        public void Add(DatFile entry, FileType file)
        {
            using (var memoryStream = new MemoryStream())
            using (var writer = new BinaryWriter(memoryStream))
            {
                file.Pack(writer);
                writer.Flush();

                Add(entry, memoryStream.ToArray());
            }
        }

        /// <summary>
        /// Writes the directory, a free block and the header. Dispose calls it.
        /// </summary>
        public void Finish()
        {
            if (finished)
                return;

            finished = true;

            var entries = new DatFile[files.Count];
            files.Values.CopyTo(entries, 0);

            int height = 1;
            while (GetCapacity(height) < entries.Length)
                height++;

            uint root = WriteNode(entries, 0, entries.Length, height);

            // The client's block allocator ends its free list with a block whose next offset is only the flag.
            uint freeBlock = (uint)stream.Position;
            var block = new byte[blockSize];
            BitConverter.TryWriteBytes(block, FreeBlockFlag);
            stream.Write(block, 0, block.Length);

            using (var memoryStream = new MemoryStream())
            using (var writer = new BinaryWriter(memoryStream))
            {
                new DatDatabaseHeader
                {
                    FileType = FileTypeMagic,
                    BlockSize = blockSize,
                    FileSize = (uint)stream.Position,
                    DataSet = header.DataSet,
                    DataSubset = header.DataSubset,
                    FreeHead = freeBlock,
                    FreeTail = freeBlock,
                    FreeCount = 1,
                    BTree = root,
                    NewLRU = header.NewLRU,
                    OldLRU = header.OldLRU,
                    UseLRU = header.UseLRU,
                    MasterMapID = header.MasterMapID,
                    EnginePackVersion = header.EnginePackVersion,
                    GamePackVersion = header.GamePackVersion,
                    VersionMajor = header.VersionMajor,
                    VersionMinor = header.VersionMinor,
                }.Pack(writer);
                writer.Flush();

                stream.Seek(HeaderOffset, SeekOrigin.Begin);
                stream.Write(memoryStream.GetBuffer(), 0, (int)memoryStream.Length);
            }

            // The transaction record the client writes when nothing is under way: no type, then its magic number "PL".
            stream.Seek(TransactionOffset, SeekOrigin.Begin);
            stream.Write(new byte[] { 0x00, 0x50, 0x4C, 0x00, 0x00 }, 0, 5);

            stream.Flush();
        }

        public void Dispose()
        {
            try
            {
                Finish();
            }
            finally
            {
                stream.Dispose();
            }
        }

        /// <summary>
        /// The number of entries a tree of this height holds: a node has up to 61 entries and one more branch than entries.
        /// </summary>
        private static long GetCapacity(int height)
        {
            long capacity = DatDirectoryHeader.MaxEntries;

            for (int i = 1; i < height; i++)
                capacity = DatDirectoryHeader.MaxEntries + (DatDirectoryHeader.MaxEntries + 1) * capacity;

            return capacity;
        }

        /// <summary>
        /// Writes the tree for entries[start..end), children before their parent, and returns the offset of its top node.
        /// Entries are spread evenly over the fewest branches that hold them, which leaves every node but the root at least half full.
        /// </summary>
        private uint WriteNode(DatFile[] entries, int start, int end, int height)
        {
            var node = new DatDirectoryHeader();

            if (height == 1)
            {
                node.Entries = new DatFile[end - start];
                Array.Copy(entries, start, node.Entries, 0, node.Entries.Length);
            }
            else
            {
                int count = end - start;
                long branchCapacity = GetCapacity(height - 1);

                int branches = (int)((count + branchCapacity + 1) / (branchCapacity + 1));

                // This node keeps one entry between each pair of branches.
                int inBranches = count - (branches - 1);
                int size = inBranches / branches;
                int larger = inBranches % branches;

                node.Entries = new DatFile[branches - 1];

                int at = start;

                for (int i = 0; i < branches; i++)
                {
                    int branchEnd = at + size + (i < larger ? 1 : 0);

                    node.Branches[i] = WriteNode(entries, at, branchEnd, height - 1);

                    at = branchEnd;

                    if (i < branches - 1)
                        node.Entries[i] = entries[at++];
                }
            }

            node.EntryCount = (uint)node.Entries.Length;

            using (var memoryStream = new MemoryStream((int)DatDirectoryHeader.ObjectSize))
            using (var writer = new BinaryWriter(memoryStream))
            {
                node.Pack(writer);
                writer.Flush();

                return WriteChain(memoryStream.ToArray());
            }
        }

        /// <summary>
        /// Writes data as a chain of blocks at the end of the file and returns the offset of the first one.
        /// </summary>
        private uint WriteChain(byte[] data)
        {
            int perBlock = (int)blockSize - 4;
            int blocks = Math.Max(1, (data.Length + perBlock - 1) / perBlock);

            long first = stream.Position;

            if (first + (long)blocks * blockSize >= FreeBlockFlag)
                throw new InvalidOperationException("A dat file holds less than 2 GB: a block's offset has 31 bits.");

            var chain = new byte[(long)blocks * blockSize];

            for (int i = 0; i < blocks; i++)
            {
                int blockAt = i * (int)blockSize;

                uint next = i < blocks - 1 ? (uint)(first + blockAt + blockSize) : 0;
                BitConverter.TryWriteBytes(new Span<byte>(chain, blockAt, 4), next);

                int dataAt = i * perBlock;
                Array.Copy(data, dataAt, chain, blockAt + 4, Math.Min(perBlock, data.Length - dataAt));
            }

            stream.Write(chain, 0, chain.Length);

            return (uint)first;
        }
    }
}
