using ACE.Server.WorldObjects;
using ACE.Server.WorldObjects.Entity;

namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessagePrivateUpdateAttributeBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                CreatureAttribute creatureAttribute = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewAttribute(0x80004001u);
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.PrivateUpdateAttribute, Writer =>
                {
                    Writer.Write(worldObject.Sequences.GetNextSequence(Sequence.SequenceType.UpdateAttribute, creatureAttribute.Attribute));
                    Writer.Write((uint)creatureAttribute.Attribute);
                    Writer.Write(creatureAttribute.Ranks);
                    Writer.Write(creatureAttribute.StartingValue);
                    Writer.Write(creatureAttribute.ExperienceSpent);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                CreatureAttribute creatureAttribute = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewAttribute(0x80004001u);
                return new GameMessagePrivateUpdateAttribute(worldObject, creatureAttribute);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
