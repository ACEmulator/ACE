using ACE.Entity;
using ACE.Entity.Enum.Properties;
using ACE.Server.Network.Sequence;
using ACE.Server.WorldObjects;
using System;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessagePublicUpdatePropertyBool;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePublicUpdatePropertyBool : GameMessage
    {
        /// <summary>
        /// Public Update of PropertyBool
        /// </summary>
        /// <param name="worldObject"></param>
        /// <param name="property"></param>
        /// <param name="value"></param>
        public GameMessagePublicUpdatePropertyBool(WorldObject worldObject, PropertyBool property, bool value)
            : base(GameMessageOpcode.PublicUpdatePropertyBool, GameMessageGroup.UIQueue, BuildMessage(new Definition(
                worldObject.Sequences.GetNextSequence(SequenceType.UpdatePropertyBool, property)[0],
                worldObject.Guid.Full,
                property,
                value)))
        {
        }
    }
}
