using ACE.Entity;
using ACE.Entity.Enum.Properties;
using ACE.Networking.Common;
using ACE.Networking.Common.GameMessages;
using ACE.Networking.Common.Sequence;
using ACE.Server.WorldObjects;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePublicUpdatePosition : GameMessage
    {
        public GameMessagePublicUpdatePosition(WorldObject worldObject, PositionType positionType, Position pos)
            : base(GameMessageOpcode.PublicUpdatePosition, GameMessageGroup.UIQueue, 45)
        {
            Writer.Write(worldObject.Sequences.GetNextSequence(SequenceType.UpdatePosition, positionType));
            Writer.WriteGuid(worldObject.Guid);
            Writer.Write((uint)positionType);
            pos.Serialize(Writer);
        }
    }
}
