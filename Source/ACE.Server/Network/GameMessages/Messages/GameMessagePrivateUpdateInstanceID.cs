using ACE.Entity.Enum.Properties;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessagePrivateUpdatePropertyInstanceID;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePrivateUpdateInstanceID : GameMessage
    {
        public GameMessagePrivateUpdateInstanceID(WorldObject worldObject, PropertyInstanceId property, uint value)
            : base(GameMessageOpcode.PrivateUpdatePropertyInstanceID, GameMessageGroup.UIQueue, BuildMessage(new Definition(
                worldObject.Sequences.GetNextSequence(Sequence.SequenceType.UpdatePropertyInstanceID, property)[0],
                property,
                value)))
        {
        }
    }
}
