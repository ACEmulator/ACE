using ACE.Entity;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessagePlayerCreate;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePlayerCreate : GameMessage
    {
        public GameMessagePlayerCreate(ObjectGuid guid)
            : base(GameMessageOpcode.PlayerCreate, GameMessageGroup.SmartboxQueue, BuildMessage(new Definition(guid.Full)))
        {
        }
    }
}
