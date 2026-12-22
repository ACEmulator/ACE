using ACE.Entity.Enum.Properties;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessagePrivateUpdatePropertyDataID;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePrivateUpdateDataID : GameMessage
    {
        public GameMessagePrivateUpdateDataID(WorldObject worldObject, PropertyDataId property, uint value)
            : base(GameMessageOpcode.PrivateUpdatePropertyDataID, GameMessageGroup.UIQueue, BuildMessage(new Definition(
                worldObject.Sequences.GetNextSequence(Sequence.SequenceType.UpdatePropertyDataID, property)[0],
                property,
                value)))
        {
        }
    }
}
