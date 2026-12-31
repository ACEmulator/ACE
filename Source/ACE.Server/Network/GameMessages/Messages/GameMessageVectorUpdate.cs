using System;
using System.Numerics;
using ACE.Server.Network.Sequence;
using ACE.Server.Network.Structure;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessageVectorUpdate;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessageVectorUpdate : GameMessage
    {
        public GameMessageVectorUpdate(WorldObject worldObject)
            : base(GameMessageOpcode.VectorUpdate, GameMessageGroup.SmartboxQueue, BuildMessage(new Definition(
                worldObject.Guid.Full,
                worldObject.PhysicsObj?.Velocity ?? Vector3.Zero,
                worldObject.PhysicsObj?.Omega ?? Vector3.Zero,
                worldObject.Sequences.GetCurrentSequenceValue(SequenceType.ObjectInstance),
                worldObject.Sequences.GetNextSequenceValue(SequenceType.ObjectVector))))
        {
        }
    }
}
