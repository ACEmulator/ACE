using ACE.Entity;
using ACE.Entity.Enum;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessagePlayEffect;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageScript : GameMessage
    {
        public GameMessageScript(ObjectGuid guid, PlayScript scriptId, float speed = 1.0f)
            : base(GameMessageOpcode.PlayEffect, GameMessageGroup.SmartboxQueue, BuildMessage(new Definition(guid.Full, scriptId, speed)))
        {
        }
    }
}
