using System.Collections.Generic;
using ACE.Entity.Enum;

namespace ACE.Server.Network.Structure
{
    public class SquelchInfo
    {
        public List<SquelchMask> Filters;
        public string PlayerName;
        public bool Account;

        public SquelchInfo()
        {
            Filters = new List<SquelchMask>();
        }

        public SquelchInfo(SquelchMask filter, string playerName, bool account)
        {
            // not sure why this is sent 4x..
            // if not sent 4x, then the 'checkbox' in the chat menu doesn't toggle

            // there doesn't appear to be any pcaps of players performing per-channel character squelches,
            // so not sure how those were handled for this packet.

            Filters = new List<SquelchMask>() { filter, filter, filter, filter };
            PlayerName = playerName;
            Account = account;
        }

        public SquelchInfo(List<SquelchMask> filters, string playerName, bool account)
        {
            Filters = filters;
            PlayerName = playerName;
            Account = account;
        }

        /// <summary>
        /// Copy constructor
        /// </summary>
        public SquelchInfo(SquelchInfo info)
        {
            Filters = info.Filters;
            PlayerName = info.PlayerName;
            Account = info.Account;
        }
    }
}
