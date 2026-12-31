using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageAdminEnvirons;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageAdminEnvirons : GameMessage
    {
        public GameMessageAdminEnvirons(Session session, EnvironChangeType environChange = EnvironChangeType.Clear)
            : base(GameMessageOpcode.AdminEnvirons, GameMessageGroup.UIQueue, BuildMessage(new Definition(environChange)))
        {
        }
    }
}
