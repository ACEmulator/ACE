using System;

using ACE.Networking.Common.Messages;

namespace ACE.Server.Network.GameMessages
{
    public abstract class GameMessage
    {
        public GameMessageOpcode Opcode { get; private set; }

        public GameMessageGroup Group { get; private set; }

        /// <summary>
        /// The whole message, the opcode included. It goes to every client that gets the message, so it must not change.
        /// </summary>
        public byte[] Data { get; }

        /// <param name="data">The whole message, as BuildMessage returns it. The message keeps the array.</param>
        protected GameMessage(GameMessageOpcode opCode, GameMessageGroup group, byte[] data)
        {
            ArgumentNullException.ThrowIfNull(data);

            Opcode = opCode;

            Group = group;

            Data = data;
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
    }
}
