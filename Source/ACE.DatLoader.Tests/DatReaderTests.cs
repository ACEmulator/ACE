using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACE.DatLoader.Tests
{
    /// <summary>
    /// A dat's files are read from a handle, without a lock. These tests write their own files and need no dat files.
    /// </summary>
    [TestClass]
    public class DatReaderTests
    {
        private sealed class Stored
        {
            public uint Offset;
            public byte[] Data;
        }

        private static string TempPath()
        {
            return Path.Combine(Path.GetTempPath(), "ACE.DatLoader.Tests-" + Guid.NewGuid().ToString("N") + ".dat");
        }

        /// <summary>
        /// Writes files as chains of sectors, as a dat holds them: the address of the next sector in a sector's first four bytes, 0 in the last one.
        /// </summary>
        private static List<Stored> WriteSectors(string path, int blockSize, int seed, bool inOrder)
        {
            var random = new Random(seed);
            var sectorDataSize = blockSize - 4;

            int[] sizes = { 0, 1, sectorDataSize - 1, sectorDataSize, sectorDataSize + 1, sectorDataSize * 2, 5000, 20000 };

            var files = new List<Stored>();
            var sectorCounts = new List<int>();
            var total = 0;

            for (int i = 0; i < 40; i++)
            {
                var data = new byte[sizes[i % sizes.Length]];
                random.NextBytes(data);

                files.Add(new Stored { Data = data });

                sectorCounts.Add(Math.Max(1, (data.Length + sectorDataSize - 1) / sectorDataSize));
                total += sectorCounts[i];
            }

            // Sector 0 is left out: no sector is at address 0.
            var places = new int[total];

            for (int i = 0; i < total; i++)
                places[i] = i + 1;

            if (!inOrder)
            {
                for (int i = total - 1; i > 0; i--)
                {
                    var j = random.Next(i + 1);
                    (places[i], places[j]) = (places[j], places[i]);
                }
            }

            var image = new byte[(total + 1) * blockSize];
            random.NextBytes(image.AsSpan(0, blockSize));

            var next = 0;

            for (int i = 0; i < files.Count; i++)
            {
                files[i].Offset = (uint)(places[next] * blockSize);

                for (int sector = 0; sector < sectorCounts[i]; sector++)
                {
                    var address = places[next++] * blockSize;
                    var last = sector == sectorCounts[i] - 1;

                    BitConverter.TryWriteBytes(image.AsSpan(address), last ? 0u : (uint)(places[next] * blockSize));

                    var start = sector * sectorDataSize;
                    var length = Math.Min(sectorDataSize, files[i].Data.Length - start);

                    files[i].Data.AsSpan(start, length).CopyTo(image.AsSpan(address + 4));
                }
            }

            File.WriteAllBytes(path, image);

            return files;
        }

        [TestMethod]
        [DataRow(0x100, true)]
        [DataRow(0x100, false)]
        [DataRow(0x400, true)]
        [DataRow(0x400, false)]
        [DataRow(0x2000, false)]
        public void AHandleReadsWhatAStreamReads(int blockSize, bool inOrder)
        {
            var path = TempPath();

            try
            {
                var files = WriteSectors(path, blockSize, 1, inOrder);

                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read))
                using (var handle = File.OpenHandle(path))
                {
                    // forwards, backwards and forwards again: a file is found in what the thread read last, or it is not
                    for (int pass = 0; pass < 3; pass++)
                    {
                        for (int n = 0; n < files.Count; n++)
                        {
                            var file = files[pass == 1 ? files.Count - 1 - n : n];
                            var size = (uint)file.Data.Length;

                            CollectionAssert.AreEqual(file.Data, new DatReader(handle, file.Offset, size, (uint)blockSize).Buffer);
                            CollectionAssert.AreEqual(file.Data, new DatReader(stream, file.Offset, size, (uint)blockSize).Buffer);
                            CollectionAssert.AreEqual(file.Data, new DatReader(path, file.Offset, size, (uint)blockSize).Buffer);
                        }
                    }
                }
            }
            finally
            {
                File.Delete(path);
            }
        }

        /// <summary>
        /// Two dats with files at the same addresses: what a thread keeps of the one is not taken for the other.
        /// </summary>
        [TestMethod]
        public void ReadsOfTwoDatsInTurn_AreKeptApart()
        {
            var firstPath = TempPath();
            var secondPath = TempPath();

            try
            {
                var first = WriteSectors(firstPath, 0x100, 1, true);
                var second = WriteSectors(secondPath, 0x100, 2, true);

                using (var firstHandle = File.OpenHandle(firstPath))
                using (var secondHandle = File.OpenHandle(secondPath))
                {
                    for (int i = 0; i < first.Count; i++)
                    {
                        Assert.AreEqual(first[i].Offset, second[i].Offset);

                        CollectionAssert.AreEqual(first[i].Data, new DatReader(firstHandle, first[i].Offset, (uint)first[i].Data.Length, 0x100).Buffer);
                        CollectionAssert.AreEqual(second[i].Data, new DatReader(secondHandle, second[i].Offset, (uint)second[i].Data.Length, 0x100).Buffer);
                    }
                }
            }
            finally
            {
                File.Delete(firstPath);
                File.Delete(secondPath);
            }
        }

        /// <summary>
        /// A file whose sectors end before its size is read. The reader of a stream reads on from the end of the sector, and the reader of a handle does the same.
        /// </summary>
        [TestMethod]
        public void AChainThatEndsEarly_IsReadOnFromTheEndOfTheSector()
        {
            const int BlockSize = 0x100;
            const uint Offset = 0x300;
            const uint Size = 700;

            var path = TempPath();

            try
            {
                var image = new byte[0x1000];
                new Random(3).NextBytes(image);

                BitConverter.TryWriteBytes(image.AsSpan((int)Offset), 0u);

                File.WriteAllBytes(path, image);

                var expected = image.AsSpan((int)Offset + 4, (int)Size).ToArray();

                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read))
                using (var handle = File.OpenHandle(path))
                {
                    CollectionAssert.AreEqual(expected, new DatReader(stream, Offset, Size, BlockSize).Buffer);
                    CollectionAssert.AreEqual(expected, new DatReader(handle, Offset, Size, BlockSize).Buffer);
                }
            }
            finally
            {
                File.Delete(path);
            }
        }

        [TestMethod]
        public void AFileBeyondTheEndOfTheDat_IsRefused_AndTheNextReadIsRight()
        {
            var path = TempPath();

            try
            {
                var files = WriteSectors(path, 0x100, 1, true);
                var length = (uint)new FileInfo(path).Length;

                using (var handle = File.OpenHandle(path))
                {
                    // a file of one sector, which the thread then has at hand
                    var small = files[3];

                    CollectionAssert.AreEqual(small.Data, new DatReader(handle, small.Offset, (uint)small.Data.Length, 0x100).Buffer);

                    Assert.ThrowsExactly<EndOfStreamException>(() => new DatReader(handle, length - 0x80, 0x100 - 4, 0x100));

                    CollectionAssert.AreEqual(small.Data, new DatReader(handle, small.Offset, (uint)small.Data.Length, 0x100).Buffer);
                }
            }
            finally
            {
                File.Delete(path);
            }
        }

        /// <summary>
        /// A dat that is kept open is read by several threads at a time.
        /// </summary>
        [TestMethod]
        public void ADatThatIsKeptOpen_IsReadByManyThreadsAtATime()
        {
            const int Count = 600;
            const int Threads = 8;

            var path = TempPath();
            DatDatabase dat = null;

            try
            {
                var contents = new byte[Count][];
                var random = new Random(4);

                using (var writer = new DatDatabaseWriter(path, new DatDatabaseHeader { BlockSize = 0x100, DataSet = DatDatabaseType.Portal }))
                {
                    for (int i = 0; i < Count; i++)
                    {
                        contents[i] = new byte[random.Next(0, 3000)];
                        random.NextBytes(contents[i]);

                        writer.Add(new DatFile { ObjectId = 0x01000000 + (uint)i, BitFlags = 0x20000 }, contents[i]);
                    }
                }

                dat = new DatDatabase(path, true);

                var wrong = 0;
                var failures = new List<Exception>();
                var threads = new Thread[Threads];

                for (int t = 0; t < Threads; t++)
                {
                    var step = 2 * t + 1;

                    threads[t] = new Thread(() =>
                    {
                        try
                        {
                            for (int n = 0; n < Count * 5; n++)
                            {
                                var i = n * step % Count;
                                var buffer = dat.GetReaderForFile(0x01000000 + (uint)i).Buffer;

                                if (!buffer.AsSpan().SequenceEqual(contents[i]))
                                    Interlocked.Increment(ref wrong);
                            }
                        }
                        catch (Exception ex)
                        {
                            lock (failures)
                                failures.Add(ex);
                        }
                    });

                    threads[t].Start();
                }

                foreach (var thread in threads)
                    thread.Join();

                Assert.AreEqual(0, failures.Count, failures.Count > 0 ? failures[0].ToString() : null);
                Assert.AreEqual(0, wrong);
            }
            finally
            {
                // DatDatabase has no way to close a file that it keeps open
                var stream = typeof(DatDatabase).GetProperty("stream", BindingFlags.NonPublic | BindingFlags.Instance);

                if (dat != null)
                    ((FileStream)stream.GetValue(dat))?.Dispose();

                File.Delete(path);
            }
        }
    }
}
