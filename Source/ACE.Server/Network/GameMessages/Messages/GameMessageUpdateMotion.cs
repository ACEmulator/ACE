using System.IO;

using ACE.Server.Entity;
using ACE.Server.Network.Sequence;
using ACE.Server.WorldObjects;
using ACE.Server.Network.Structure;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageUpdateMotion : GameMessage
    {
        public GameMessageUpdateMotion(WorldObject wo, MovementData movementData)
            : base(GameMessageOpcode.Motion, GameMessageGroup.SmartboxQueue, Build(wo, movementData))
        {
        }

        public GameMessageUpdateMotion(WorldObject wo, Motion motion)
            : base(GameMessageOpcode.Motion, GameMessageGroup.SmartboxQueue, Build(wo, new MovementData(wo, motion)))
        {
        }

        public void Send(WorldObject wo, MovementData movementData)
        {
            Write(Writer, wo, movementData);
        }

        private static byte[] Build(WorldObject wo, MovementData movementData)
        {
            var writer = StartBuild(GameMessageOpcode.Motion);

            Write(writer, wo, movementData);

            return FinishBuild(writer);
        }

        private static void Write(BinaryWriter writer, WorldObject wo, MovementData movementData)
        {
            writer.WriteGuid(wo.Guid);
            writer.Write(wo.Sequences.GetCurrentSequence(SequenceType.ObjectInstance));
            writer.Write(movementData);
        }
    }
}
