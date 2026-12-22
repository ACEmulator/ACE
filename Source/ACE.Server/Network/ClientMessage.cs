using System.IO;
using System.Text;

namespace ACE.Server.Network
{
    public class ClientMessage
    {
        // The client's strings are one byte per character, in the code page WriteString16L writes (Windows-1252).
        // BinaryReader's default, UTF-8, damaged a byte over 0x7F or read it together with the bytes after it.
        private static readonly Encoding ClientEncoding = CodePagesEncodingProvider.Instance.GetEncoding(1252);

        public MemoryStream Data { get; }

        public BinaryReader Payload { get; }

        public uint Opcode { get; }

        /// <param name="fields">What follows the message's header: for a game action, what follows its sequence and its type.</param>
        public ClientMessage(uint opcode, byte[] fields)
        {
            Data = new MemoryStream(fields);
            Payload = new BinaryReader(Data, ClientEncoding);
            Opcode = opcode;
        }
    }
}
