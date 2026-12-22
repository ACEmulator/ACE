using ACE.Entity.Enum.Properties;
using ACE.Server.Network.Sequence;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessagePrivateUpdatePropertyInt;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePrivateUpdatePropertyInt : GameMessage
    {
        public GameMessagePrivateUpdatePropertyInt(WorldObject worldObject, PropertyInt property, int value)
            : base(GameMessageOpcode.PrivateUpdatePropertyInt, GameMessageGroup.UIQueue, BuildMessage(new Definition(
                worldObject.Sequences.GetNextSequence(SequenceType.UpdatePropertyInt, property)[0],
                property,
                value)))
        {
        }
    }
}
