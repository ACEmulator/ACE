using System;

namespace ACE.Networking.Common.Messages
{
    /// <summary>
    /// Something that messages are sent through: a connection of either role.
    /// </summary>
    public interface IMessageSender
    {
        /// <summary>
        /// Sends a whole message, its opcode first. The bytes are copied.
        /// </summary>
        void Send(GameMessageGroup queue, ReadOnlySpan<byte> message);
    }
}
