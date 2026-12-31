using System;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageAccountBanned;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageAccountBanned : GameMessage
    {
        /// <summary>
        /// Tells the client the player has been banned from the server.
        /// </summary>
        public GameMessageAccountBanned(DateTime BanExpiration, string Reason = null)
            : base(GameMessageOpcode.AccountBanned, GameMessageGroup.UIQueue, BuildMessage(new Definition((uint)(BanExpiration - DateTime.UtcNow).TotalSeconds, Reason)))
        {
        }
    }
}
