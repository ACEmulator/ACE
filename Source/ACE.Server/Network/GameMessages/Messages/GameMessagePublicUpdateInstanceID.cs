using ACE.Entity;
using ACE.Entity.Enum.Properties;
using ACE.Server.Network.Sequence;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessagePublicUpdateInstanceId;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePublicUpdateInstanceID : GameMessage
    {
        public GameMessagePublicUpdateInstanceID(WorldObject worldObject, PropertyInstanceId property, ObjectGuid instanceGuid)
            : base(GameMessageOpcode.PublicUpdateInstanceId, GameMessageGroup.UIQueue, BuildMessage(new Definition(
                worldObject.Sequences.GetNextSequence(SequenceType.UpdatePropertyInstanceID, property)[0],
                worldObject.Guid.Full,
                property,
                instanceGuid.Full)))
        {
        }
    }
}
