namespace ACE.Networking.Client.Protocol
{
    /// <summary>
    /// Which of the server's two ports a datagram goes to
    /// </summary>
    public enum ServerPort
    {
        /// <summary>
        /// The port that the client logs in to. Nearly everything goes here.
        /// </summary>
        Primary,

        /// <summary>
        /// The primary port plus one. It takes the connect response and the keep-alive command.
        /// </summary>
        Secondary
    }
}
