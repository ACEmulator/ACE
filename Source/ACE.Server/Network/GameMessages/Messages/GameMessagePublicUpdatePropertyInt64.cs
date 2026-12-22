using ACE.Entity;
using ACE.Entity.Enum.Properties;
using ACE.Server.Network.Sequence;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessagePublicUpdatePropertyInt64;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePublicUpdatePropertyInt64 : GameMessage
    {
        /// <summary>
        ///
        /// </summary>
        /// <param name="worldObject"></param>
        /// <param name="property"></param>
        /// <param name="value"></param>
        public GameMessagePublicUpdatePropertyInt64(WorldObject worldObject, PropertyInt64 property, long value)
            : base(GameMessageOpcode.PublicUpdatePropertyInt64, GameMessageGroup.UIQueue, BuildMessage(new Definition(
                worldObject.Sequences.GetNextSequence(SequenceType.UpdatePropertyInt64, property)[0],
                worldObject.Guid.Full,
                property,
                value)))
        {
        }
    }
}
