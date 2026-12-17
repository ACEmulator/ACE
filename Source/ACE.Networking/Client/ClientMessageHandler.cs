using System;

using ACE.Networking.Common;

namespace ACE.Networking.Client
{
    /// <summary>
    /// Takes a whole message from the server as soon as it is whole, on the thread that received its last packet.<para />
    /// The calls for a connection come one at a time, in the order in which the messages became whole, on threads of the thread pool.
    /// The connection is locked meanwhile, so nothing else of it moves until the call returns:
    /// a handler that waits there for another thread that is calling into the same connection never returns.
    /// It can queue, send and log off on that connection itself.<para />
    /// The span is the connection's own buffer, and is valid only during the call.
    /// </summary>
    /// <param name="queue">The queue that the server sent it in</param>
    /// <param name="message">The message, which starts with its opcode</param>
    public delegate void ClientMessageHandler(GameMessageGroup queue, ReadOnlySpan<byte> message);
}
