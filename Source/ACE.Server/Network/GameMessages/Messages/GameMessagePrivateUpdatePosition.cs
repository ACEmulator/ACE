using ACE.Entity;
using ACE.Entity.Enum.Properties;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessagePrivateUpdatePosition;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePrivateUpdatePosition : GameMessage
    {
        public GameMessagePrivateUpdatePosition(WorldObject worldObject, PositionType positionType, Position pos)
            : base(GameMessageOpcode.PrivateUpdatePosition, GameMessageGroup.UIQueue, BuildMessage(new Definition(
                worldObject.Sequences.GetNextSequence(Sequence.SequenceType.UpdatePosition, positionType)[0],
                positionType,
                new WorldPosition(pos.Cell, pos.Pos, pos.Rotation))))
        {
        }
    }
}
