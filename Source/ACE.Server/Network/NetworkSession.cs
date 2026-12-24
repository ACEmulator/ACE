using System;
using System.Collections.Generic;

using ACE.Networking.Server;
using ACE.Server.Network.GameMessages;

namespace ACE.Server.Network
{
    /// <summary>
    /// A session's way to its client: the connection of ACE.Networking, which builds, sends and resends the packets.
    /// </summary>
    public sealed class NetworkSession
    {
        private readonly ServerConnection connection;

        public NetworkSession(ServerConnection connection)
        {
            this.connection = connection;
        }

        public ServerConnection Connection => connection;

        public ushort ClientId => connection.ClientId;

        /// <summary>
        /// Queues messages for the client. They leave with the connection's next update, in this order.<para />
        /// This may be called from many threads.
        /// </summary>
        public void EnqueueSend(params ReadOnlySpan<GameMessage> messages)
        {
            foreach (var message in messages)
                Send(message);
        }

        /// <summary>
        /// Queues messages for the client. They leave with the connection's next update, in this order.<para />
        /// This may be called from many threads.
        /// </summary>
        public void EnqueueSend(GameMessage[] messages)
        {
            // mods that were built when the method above took an array call this one
            EnqueueSend(messages.AsSpan());
        }

        /// <summary>
        /// Queues messages for the client. They leave with the connection's next update, in this order.<para />
        /// This may be called from many threads.
        /// </summary>
        public void EnqueueSend(IEnumerable<GameMessage> messages)
        {
            foreach (var message in messages)
                Send(message);
        }

        private void Send(GameMessage message)
        {
            // the connection copies the bytes
            connection.Send((ACE.Networking.Common.GameMessageGroup)message.Group, new ReadOnlySpan<byte>(message.DataBuffer, 0, message.DataLength));
        }

        /// <summary>
        /// Sends what waits, once, and ends the connection.
        /// </summary>
        public void Close()
        {
            connection.Close();
        }
    }
}
