namespace ACE.Networking.Client
{
    /// <summary>
    /// Why a client's connection ended
    /// </summary>
    public enum DisconnectReason
    {
        None,

        /// <summary>
        /// This side logged off.
        /// </summary>
        LoggedOff,

        /// <summary>
        /// The server never answered the login request.
        /// </summary>
        LoginTimedOut,

        /// <summary>
        /// Nothing arrived from the server for 140 seconds.
        /// </summary>
        TimedOut,

        /// <summary>
        /// The server ended the connection. The error ids say why.
        /// </summary>
        ServerDisconnected,

        /// <summary>
        /// The server reported an error. The error ids say which.
        /// </summary>
        ServerError,

        /// <summary>
        /// The socket failed.
        /// </summary>
        SocketError
    }
}
