namespace ACE.Networking.Client
{
    /// <summary>
    /// How a client's connection ended.<para />
    /// The error ids are those of the server's NetError, a string and its string table, when it sent one.
    /// </summary>
    public readonly record struct ConnectionClosed(DisconnectReason Reason, uint ErrorStringId = 0, uint ErrorTableId = 0);
}
