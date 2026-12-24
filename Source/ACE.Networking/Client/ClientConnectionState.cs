namespace ACE.Networking.Client
{
    public enum ClientConnectionState
    {
        /// <summary>
        /// Nothing has been sent yet.
        /// </summary>
        NotStarted,

        /// <summary>
        /// The login request is out, and is sent again every 2 seconds until the server's connect request arrives.
        /// </summary>
        LoggingIn,

        /// <summary>
        /// The connect response is out, and is sent again 3 times a second until the server sends anything else.
        /// </summary>
        Connecting,

        /// <summary>
        /// Messages flow both ways.
        /// </summary>
        Connected,

        /// <summary>
        /// The connection is over. <see cref="ConnectionClosed"/> says why.
        /// </summary>
        Closed
    }
}
