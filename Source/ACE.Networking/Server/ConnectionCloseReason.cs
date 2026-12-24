namespace ACE.Networking.Server
{
    public enum ConnectionCloseReason
    {
        ClosedByServer,

        /// <summary>
        /// The client sent a disconnect.
        /// </summary>
        ClientDisconnected,

        /// <summary>
        /// The client gave up on the connection, and said so.
        /// </summary>
        ClientNetError,

        /// <summary>
        /// The client's unfinished or early messages went over the limits.
        /// </summary>
        TooMuchHeld,

        /// <summary>
        /// Nothing valid came from the client for too long.
        /// </summary>
        TimedOut
    }
}
