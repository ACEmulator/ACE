using ACE.Networking.Common;
using ACE.Networking.Common.GameMessages;
using ACE.Networking.Common.Sequence;
using ACE.Server.Entity;
using ACE.Server.WorldObjects;
using ACE.Server.Network.Structure;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageUpdateMotion : GameMessage
    {
        public GameMessageUpdateMotion(WorldObject wo, MovementData movementData)
            : base(GameMessageOpcode.Motion, GameMessageGroup.SmartboxQueue, 88) // 88 is the max seen in retail pcaps
        {
            Send(wo, movementData);
        }

        public GameMessageUpdateMotion(WorldObject wo, Motion motion)
            : base(GameMessageOpcode.Motion, GameMessageGroup.SmartboxQueue, 88) // 88 is the max seen in retail pcaps
        {
            Send(wo, new MovementData(wo, motion));
        }

        public void Send(WorldObject wo, MovementData movementData)
        {
            Writer.WriteGuid(wo.Guid);
            Writer.Write(wo.Sequences.GetCurrentSequence(SequenceType.ObjectInstance));
            Writer.Write(movementData);
        }
    }
}
