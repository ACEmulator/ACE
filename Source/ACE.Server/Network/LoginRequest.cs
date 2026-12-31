using System.Text;

using ACE.Networking.Common.Messages;
using ACE.Networking.Common.Packets;

using NetAuthType = ACE.Server.Network.Enum.NetAuthType;

namespace ACE.Server.Network
{
    /// <summary>
    /// What a client's login request says, kept past the packet it came in.
    /// </summary>
    public class LoginRequest
    {
        public NetAuthType NetAuthType { get; }
        public uint Timestamp { get; }
        public string Account { get; }
        public string Password { get; }
        public string GlsTicket { get; }
        public string ClientVersion { get; }

        public LoginRequest(in LoginRequestHeader header)
        {
            ClientVersion = WireText.GetString(header.ClientVersion);      // should be "1802" for end of retail client
            NetAuthType = (NetAuthType)(uint)header.AuthType;
            Timestamp = header.Timestamp;

            // Read as UTF-8, as the server always has: an account or a password with other than ASCII characters still matches what the database holds
            Account = Encoding.UTF8.GetString(header.Account);

            if (NetAuthType == NetAuthType.AccountPassword)
                Password = Encoding.UTF8.GetString(header.Secret);
            else if (NetAuthType == NetAuthType.GlsTicket)
                GlsTicket = Encoding.UTF8.GetString(header.Secret);
        }
    }
}
