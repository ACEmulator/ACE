using ACE.Networking.Common.Messages;
using ACE.Server.Entity;
using ACE.Server.Network.Sequence;
using ACE.Server.Network.Structure;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageMovementEvent;
using Movement = ACE.Networking.Common.Messages.Structures.MovementData;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageUpdateMotion : GameMessage
    {
        public GameMessageUpdateMotion(WorldObject wo, MovementData movementData)
            : base(GameMessageOpcode.Motion, GameMessageGroup.SmartboxQueue, BuildMessage(Describe(wo, movementData.IsAutonomous, movementData.ToDefinition())))
        {
        }

        public GameMessageUpdateMotion(WorldObject wo, Motion motion)
            : base(GameMessageOpcode.Motion, GameMessageGroup.SmartboxQueue, BuildMessage(Describe(wo, motion.IsAutonomous, motion.ToDefinition())))
        {
        }

        public void Send(WorldObject wo, MovementData movementData)
        {
            var data = BuildMessage(Describe(wo, movementData.IsAutonomous, movementData.ToDefinition()));

            Writer.Write(data, MessageHeader.Size, data.Length - MessageHeader.Size);
        }

        private static Definition Describe(WorldObject wo, bool isAutonomous, in Movement movement)
        {
            // note that this increments the object's movement sequence, and its server control sequence unless the client moved it
            var sequences = wo.Sequences;
            var instanceSequence = sequences.GetCurrentSequenceValue(SequenceType.ObjectInstance);
            var movementSequence = sequences.GetNextSequenceValue(SequenceType.ObjectMovement);
            var serverControlSequence = isAutonomous ? sequences.GetCurrentSequenceValue(SequenceType.ObjectServerControl) : sequences.GetNextSequenceValue(SequenceType.ObjectServerControl);

            return new Definition(wo.Guid.Full, instanceSequence, movementSequence, serverControlSequence, isAutonomous, movement);
        }
    }
}
