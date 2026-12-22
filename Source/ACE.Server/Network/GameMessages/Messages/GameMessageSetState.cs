using ACE.Entity.Enum;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageSetState;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageSetState : GameMessage
    {
        public GameMessageSetState(WorldObject worldObject, PhysicsState state)
            : base(GameMessageOpcode.SetState, GameMessageGroup.SmartboxQueue, BuildMessage(new Definition(
                worldObject.Guid.Full,
                state,
                worldObject.Sequences.GetCurrentSequenceValue(Sequence.SequenceType.ObjectInstance),
                worldObject.Sequences.GetNextSequenceValue(Sequence.SequenceType.ObjectState))))
        {
        }
    }
}
