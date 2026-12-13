using ACE.Entity;
using ACE.Entity.Enum;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageScript : GameMessage
    {
        public GameMessageScript(ObjectGuid guid, PlayScript scriptId, float speed = 1.0f)
            : base(GameMessageOpcode.PlayEffect, GameMessageGroup.SmartboxQueue, Build(guid, scriptId, speed))
        {
        }

        private static byte[] Build(ObjectGuid guid, PlayScript scriptId, float speed)
        {
            var writer = StartBuild(GameMessageOpcode.PlayEffect);

            writer.WriteGuid(guid);
            writer.Write((uint)scriptId);
            writer.Write(speed);

            return FinishBuild(writer);
        }
    }
}
