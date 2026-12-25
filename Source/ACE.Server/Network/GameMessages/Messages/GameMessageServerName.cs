using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageServerName;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageServerName : GameMessage
    {
        public GameMessageServerName(string serverName, int currentConnections = 0, int maxConnections = -1)
            : base(GameMessageOpcode.ServerName, GameMessageGroup.UIQueue, BuildMessage(new Definition(currentConnections, maxConnections, serverName)))
        {
        }
    }
}
