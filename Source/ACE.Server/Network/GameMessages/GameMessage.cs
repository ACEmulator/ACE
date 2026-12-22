using System;
using System.Threading;

using ACE.Networking.Common.Messages;

namespace ACE.Server.Network.GameMessages
{
    public abstract class GameMessage
    {
        public GameMessageOpcode Opcode { get; private set; }

        public GameMessageGroup Group { get; private set; }

        /// <summary>
        /// The whole message, when it was built before the constructor ran. Such a message has no stream and no writer until Data or Writer is read.<para />
        /// Once the stream exists it is the message, because it can be written to.
        /// </summary>
        private readonly byte[] builtData;

        private System.IO.MemoryStream data;

        private System.IO.BinaryWriter writer;

        public System.IO.MemoryStream Data
        {
            get => data ?? CreateData();
            private set => data = value;
        }

        protected System.IO.BinaryWriter Writer
        {
            get => writer ?? CreateWriter();
            private set => writer = value;
        }

        /// <summary>
        /// The message's length in bytes. The send path reads this and DataBuffer, which make no stream for a message that has none.
        /// </summary>
        internal int DataLength
        {
            get
            {
                var stream = data;

                return stream != null ? (int)stream.Length : builtData.Length;
            }
        }

        /// <summary>
        /// The array that holds the message, from its first element. It can be longer than DataLength.
        /// </summary>
        internal byte[] DataBuffer
        {
            get
            {
                var stream = data;

                return stream != null ? stream.GetBuffer() : builtData;
            }
        }

        protected GameMessage(GameMessageOpcode opCode, GameMessageGroup group)
        {
            Opcode = opCode;

            Group = group;

            Data = new System.IO.MemoryStream();

            Writer = new System.IO.BinaryWriter(Data);

            if (Opcode != GameMessageOpcode.None)
                Writer.Write((uint)Opcode);
        }

        /// <param name="dataInitialCapacity">
        /// This is an optimization to help us seed the Data MemoryStream with an initial capacity.<para />
        /// MemoryStream starts off as 0 capacity, then the first use it initailizes an array of 256 bytes, then doubles each type capacity is reached.<para />
        /// By using the out of the box method for all, we can be over allocating for some opcodes, and re-allocating (via array doubling) for others<para />
        /// We're only helping Data with an initial capacity. If the MemoryStream needs more, it will still double itself and work as intended.
        /// </param>
        protected GameMessage(GameMessageOpcode opCode, GameMessageGroup group, int dataInitialCapacity)
        {
            Opcode = opCode;

            Group = group;

            Data = new System.IO.MemoryStream(dataInitialCapacity);

            Writer = new System.IO.BinaryWriter(Data);

            if (Opcode != GameMessageOpcode.None)
                Writer.Write((uint)Opcode);
        }

        /// <summary>
        /// For a message that is built before its constructor runs, with StartBuild and FinishBuild. That saves the stream and the writer of its own, and its array is no longer than the message.
        /// </summary>
        /// <param name="data">The whole message, the opcode included. The message keeps the array, so it must not change afterwards.</param>
        protected GameMessage(GameMessageOpcode opCode, GameMessageGroup group, byte[] data)
        {
            ArgumentNullException.ThrowIfNull(data);

            Opcode = opCode;

            Group = group;

            builtData = data;
        }

        [ThreadStatic]
        private static System.IO.BinaryWriter buildWriter;

        /// <summary>
        /// Returns the thread's writer for building a message, empty but for the opcode. Write the message with it and pass FinishBuild's array to the constructor that takes one.
        /// </summary>
        protected static System.IO.BinaryWriter StartBuild(GameMessageOpcode opCode)
        {
            // The writer is out of its slot while a build has it, so a message built during that build gets another.
            var writer = buildWriter ?? new System.IO.BinaryWriter(new System.IO.MemoryStream(256));
            buildWriter = null;

            writer.BaseStream.SetLength(0);

            if (opCode != GameMessageOpcode.None)
                writer.Write((uint)opCode);

            return writer;
        }

        /// <summary>
        /// Returns what was written since StartBuild, in an array of its length, and takes the writer back.
        /// </summary>
        protected static byte[] FinishBuild(System.IO.BinaryWriter writer)
        {
            var data = ((System.IO.MemoryStream)writer.BaseStream).ToArray();

            buildWriter = writer;

            return data;
        }

        /// <summary>
        /// Returns a whole message as its definition in ACE.Networking writes it, for the constructor that takes an array.
        /// </summary>
        protected static byte[] BuildMessage<T>(in T message) where T : IGameMessage<T>
        {
            var writer = new MessageWriter(stackalloc byte[BuildBufferSize], growable: true);

            try
            {
                MessageHeader.Write(ref writer, T.Opcode);
                message.Write(ref writer);

                return writer.WrittenSpan.ToArray();
            }
            finally
            {
                writer.Dispose();
            }
        }

        /// <summary>
        /// A longer message moves to an array from the pool while it is written.
        /// </summary>
        protected const int BuildBufferSize = 512;

        private System.IO.MemoryStream CreateData()
        {
            // As the other constructors leave a stream: the message in it, the position at its end, and able to grow.
            var stream = new System.IO.MemoryStream(builtData.Length);
            stream.Write(builtData, 0, builtData.Length);

            // A message queued to several sessions can get here on two threads at once. Both must get the same stream.
            return Interlocked.CompareExchange(ref data, stream, null) ?? stream;
        }

        private System.IO.BinaryWriter CreateWriter()
        {
            var created = new System.IO.BinaryWriter(Data);

            return Interlocked.CompareExchange(ref writer, created, null) ?? created;
        }
    }
}
