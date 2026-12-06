using System.IO;
using System.Text;

namespace ACE.Networking.Common
{
    public class ClientMessage
    {
        // The client's strings are one byte per character, in the code page WriteString16L writes (Windows-1252).
        // BinaryReader's default, UTF-8, damaged a byte over 0x7F or read it together with the bytes after it.
        private static readonly Encoding ClientEncoding = CodePagesEncodingProvider.Instance.GetEncoding(1252);

        public MemoryStream Data { get; }

        public BinaryReader Payload { get; }

        public uint Opcode { get; }

        /// <exception cref="EndOfStreamException">stream must be at least 4 bytes in length remaining to read</exception>
        public ClientMessage(MemoryStream stream)
        {
            Data = stream;
            Payload = new BinaryReader(Data, ClientEncoding);
            Opcode = Payload.ReadUInt32();
        }

        /// <exception cref="EndOfStreamException">data must be at least 4 bytes in length</exception>
        public ClientMessage(byte[] data)
        {
            Data = new MemoryStream(data);
            Payload = new BinaryReader(Data, ClientEncoding);
            Opcode = Payload.ReadUInt32();
        }
    }
}
