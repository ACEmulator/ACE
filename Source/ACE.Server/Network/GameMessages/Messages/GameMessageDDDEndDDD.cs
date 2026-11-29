using ACE.Networking.Common;
using ACE.Networking.Common.GameMessages;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageDDDEndDDD : GameMessage
    {
        public GameMessageDDDEndDDD()
            : base(GameMessageOpcode.DDD_EndDDD, GameMessageGroup.DatabaseQueue, 4)
        {
        }
    }
}
