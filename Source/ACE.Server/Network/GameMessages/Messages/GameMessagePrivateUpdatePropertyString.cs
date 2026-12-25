using ACE.Entity.Enum.Properties;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessagePrivateUpdatePropertyString;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePrivateUpdatePropertyString : GameMessage
    {
        public GameMessagePrivateUpdatePropertyString(WorldObject worldObject, PropertyString property, string value)
            : base(GameMessageOpcode.PrivateUpdatePropertyString, GameMessageGroup.UIQueue, BuildMessage(new Definition(
                worldObject.Sequences.GetNextSequence(Sequence.SequenceType.UpdatePropertyString, property)[0],
                property,
                value)))
        {
        }
    }
}
