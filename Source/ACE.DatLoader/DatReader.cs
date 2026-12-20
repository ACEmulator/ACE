using System;
using System.IO;

using Microsoft.Win32.SafeHandles;

namespace ACE.DatLoader
{
    public class DatReader
    {
        public byte[] Buffer { get; }

        public DatReader(string datFilePath, uint offset, uint size, uint blockSize)
        {
            using (var stream = new FileStream(datFilePath, FileMode.Open, FileAccess.Read))
            {
                Buffer = ReadDat(stream, offset, size, blockSize);

                stream.Close();
            }
        }

        public DatReader(FileStream stream, uint offset, uint size, uint blockSize)
        {
            Buffer = ReadDat(stream, offset, size, blockSize);
        }

        /// <summary>
        /// Reads at the file's own offsets and never moves the handle's position, so any number of threads can read from one handle at a time.
        /// </summary>
        public DatReader(SafeFileHandle handle, uint offset, uint size, uint blockSize)
        {
            Buffer = ReadDat(handle, offset, size, blockSize);
        }

        private const int WindowSize = 4096;

        // The part of a dat that this thread read last. Files that follow one another in a dat are mostly asked for one after the other,
        // so the next file is often in it.
        [ThreadStatic]
        private static byte[] threadWindow;

        [ThreadStatic]
        private static SafeFileHandle threadWindowHandle;

        [ThreadStatic]
        private static long threadWindowStart;

        [ThreadStatic]
        private static int threadWindowLength;

        private static byte[] ReadDat(SafeFileHandle handle, uint offset, uint size, uint blockSize)
        {
            var buffer = new byte[size];

            var sectorDataSize = (int)blockSize - 4;

            var window = threadWindow;

            if (window == null || window.Length < blockSize)
            {
                threadWindow = window = new byte[Math.Max(WindowSize, blockSize)];
                threadWindowHandle = null;
            }

            var windowStart = threadWindowStart;
            var windowLength = threadWindowHandle == handle ? threadWindowLength : 0;

            long address = offset;
            var bufferOffset = 0;

            while (size > 0)
            {
                // A sector is the address of the next sector, in its first four bytes, and then its data.
                var dataSize = (int)Math.Min(size, (uint)sectorDataSize);

                if (address < windowStart || address + 4 + dataSize > windowStart + windowLength)
                {
                    // the window is nobody's until this read is through
                    threadWindowHandle = null;

                    windowStart = address;
                    windowLength = 0;

                    while (windowLength < 4 + dataSize)
                    {
                        var read = RandomAccess.Read(handle, window.AsSpan(windowLength), windowStart + windowLength);

                        if (read == 0)
                            throw new EndOfStreamException();

                        windowLength += read;
                    }
                }

                var sector = window.AsSpan((int)(address - windowStart), 4 + dataSize);

                sector.Slice(4).CopyTo(buffer.AsSpan(bufferOffset));

                bufferOffset += dataSize;
                size -= (uint)dataSize;

                var nextAddress = BitConverter.ToUInt32(sector);

                if (nextAddress == 0 && size > 0)
                {
                    // There is no next sector, and the file is not through. The reader of a stream takes what follows the sector, so this one does too.
                    var rest = buffer.AsSpan(bufferOffset);
                    var restAddress = address + blockSize;

                    while (rest.Length > 0)
                    {
                        var read = RandomAccess.Read(handle, rest, restAddress);

                        if (read == 0)
                            throw new EndOfStreamException();

                        rest = rest.Slice(read);
                        restAddress += read;
                    }

                    break;
                }

                address = nextAddress;
            }

            threadWindowHandle = handle;
            threadWindowStart = windowStart;
            threadWindowLength = windowLength;

            return buffer;
        }

        private static byte[] ReadDat(FileStream stream, uint offset, uint size, uint blockSize)
        {
            var buffer = new byte[size];

            stream.Seek(offset, SeekOrigin.Begin);

            // Dat "file" is broken up into sectors that are not neccessarily congruous. Next address is stored in first four bytes of each sector.
            uint nextAddress = GetNextAddress(stream, 0);

            int bufferOffset = 0;

            while (size > 0)
            {
                if (nextAddress == 0)
                {
                    stream.ReadExactly(buffer, bufferOffset, Convert.ToInt32(size));
                    size = 0; // We know we've read the only/last sector, so just set this to zero to proceed.
                }
                else
                {
                    stream.ReadExactly(buffer, bufferOffset, Convert.ToInt32(blockSize) - 4); // Read in our sector into the buffer[]
                    bufferOffset += Convert.ToInt32(blockSize) - 4; // Adjust this so we know where in our buffer[] the next sector gets appended to
                    stream.Seek(nextAddress, SeekOrigin.Begin); // Move the file pointer to the start of the next sector we read above.
                    nextAddress = GetNextAddress(stream, 0); // Get the start location of the next sector.
                    size -= (blockSize - 4); // Decrease this by the amount of data we just read into buffer[] so we know how much more to go
                }
            }

            return buffer;
        }

        private static uint GetNextAddress(FileStream stream, int relOffset)
        {
            // The location of the start of the next sector is the first four bytes of the current sector. This should be 0x00000000 if no next sector.
            byte[] nextAddressBytes = new byte[4];

            if (relOffset != 0)
                stream.Seek(relOffset, SeekOrigin.Current); // To be used to back up 4 bytes from the origin at the start

            stream.ReadExactly(nextAddressBytes, 0, 4);

            return BitConverter.ToUInt32(nextAddressBytes, 0);
        }
    }
}
