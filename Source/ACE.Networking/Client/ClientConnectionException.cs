using System;

namespace ACE.Networking.Client
{
    /// <summary>
    /// A connection ended before it was established.
    /// </summary>
    public sealed class ClientConnectionException : Exception
    {
        public ClientConnectionException(ConnectionClosed closed)
            : base($"The connection closed before it was established: {closed.Reason}.")
        {
            Closed = closed;
        }

        public ConnectionClosed Closed { get; }
    }
}
