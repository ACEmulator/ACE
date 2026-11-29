using ACE.Entity.Enum;
using ACE.Networking.Common;
using ACE.Networking.Common.GameMessages;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageAdminEnvirons : GameMessage
    {
        public GameMessageAdminEnvirons(Session session, EnvironChangeType environChange = EnvironChangeType.Clear)
            : base(GameMessageOpcode.AdminEnvirons, GameMessageGroup.UIQueue, 8)
        {
            Writer.Write((uint)environChange);
        }
    }
}
