using ACE.Entity;
using ACE.Entity.Enum.Properties;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessagePublicUpdatePosition;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePublicUpdatePosition : GameMessage
    {
        public GameMessagePublicUpdatePosition(WorldObject worldObject, PositionType positionType, Position pos)
            : base(GameMessageOpcode.PublicUpdatePosition, GameMessageGroup.UIQueue, BuildMessage(new Definition(
                worldObject.Sequences.GetNextSequence(Sequence.SequenceType.UpdatePosition, positionType)[0],
                worldObject.Guid.Full,
                positionType,
                new WorldPosition(pos.Cell, pos.Pos, pos.Rotation))))
        {
        }
    }
}
