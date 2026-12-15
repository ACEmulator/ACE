namespace ACE.Networking.Server
{
    public enum ServerConnectionState
    {
        /// <summary>
        /// The client's login request has not been accepted yet.
        /// </summary>
        AwaitingLogin,

        /// <summary>
        /// The connect request has gone out, with the seeds of the checksum keys, and the client has not answered it yet.
        /// </summary>
        AwaitingConnectResponse,

        Connected,

        Closed
    }
}
