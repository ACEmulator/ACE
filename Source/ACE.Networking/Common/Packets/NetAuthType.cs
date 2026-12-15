namespace ACE.Networking.Common.Packets
{
    /// <summary>
    /// How a login request authenticates
    /// </summary>
    public enum NetAuthType : uint
    {
        Undef           = 0x00000000,
        Account         = 0x00000001,
        AccountPassword = 0x00000002,
        GlsTicket       = 0x40000002
    }
}
