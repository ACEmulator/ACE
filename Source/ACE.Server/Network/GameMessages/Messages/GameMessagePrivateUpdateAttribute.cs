using ACE.Server.WorldObjects;
using ACE.Server.WorldObjects.Entity;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessagePrivateUpdateAttribute;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePrivateUpdateAttribute : GameMessage
    {
        public GameMessagePrivateUpdateAttribute(WorldObject worldObject, CreatureAttribute creatureAttribute)
            : base(GameMessageOpcode.PrivateUpdateAttribute, GameMessageGroup.UIQueue, BuildMessage(new Definition(
                worldObject.Sequences.GetNextSequence(Sequence.SequenceType.UpdateAttribute, creatureAttribute.Attribute)[0],
                creatureAttribute.Attribute,
                creatureAttribute.Ranks,
                creatureAttribute.StartingValue,
                creatureAttribute.ExperienceSpent)))
        {
        }
    }
}
