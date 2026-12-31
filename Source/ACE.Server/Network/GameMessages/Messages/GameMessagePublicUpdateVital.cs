using ACE.Entity.Enum.Properties;
using ACE.Server.WorldObjects;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessagePublicUpdateVital;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePublicUpdateVital : GameMessage
    {
        public GameMessagePublicUpdateVital(WorldObject worldObject, PropertyAttribute2nd attribute, uint ranks, uint baseValue, uint totalInvestment, uint currentValue)
            : base(GameMessageOpcode.PublicUpdateVital, GameMessageGroup.UIQueue, BuildMessage(new Definition(
                worldObject.Sequences.GetNextSequence(Sequence.SequenceType.UpdateAttribute2ndLevel, attribute)[0],
                worldObject.Guid.Full,
                attribute,
                ranks,
                baseValue,
                totalInvestment,
                currentValue)))
        {
        }
    }
}
