using ACE.Entity;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessagePlayerKilled;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePlayerKilled : GameMessage
    {
        public GameMessagePlayerKilled(string deathMessage, ObjectGuid victimId, ObjectGuid killerId)
            : base(GameMessageOpcode.PlayerKilled, GameMessageGroup.UIQueue, BuildMessage(new Definition(deathMessage, victimId.Full, killerId.Full)))
        {
            // player broadcasts when they die, including to self
        }
    }
}
