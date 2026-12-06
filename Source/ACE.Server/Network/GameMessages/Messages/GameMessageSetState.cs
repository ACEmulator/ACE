using ACE.Entity.Enum;
using ACE.Networking.Common;
using ACE.Networking.Common.GameMessages;
using ACE.Networking.Common.Sequence;
using ACE.Server.WorldObjects;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageSetState : GameMessage
    {
        public GameMessageSetState(WorldObject worldObject, PhysicsState state)
            : base(GameMessageOpcode.SetState, GameMessageGroup.SmartboxQueue, 16)
        {
            Writer.WriteGuid(worldObject.Guid);
            Writer.Write((uint)state);
            Writer.Write(worldObject.Sequences.GetCurrentSequence(SequenceType.ObjectInstance));
            Writer.Write(worldObject.Sequences.GetNextSequence(SequenceType.ObjectState));
        }
    }
}
