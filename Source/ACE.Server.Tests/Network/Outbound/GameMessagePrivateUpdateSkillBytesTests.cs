using ACE.Server.WorldObjects;
using ACE.Server.WorldObjects.Entity;

namespace ACE.Server.Network.GameMessages.Messages
{
    [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
    public class GameMessagePrivateUpdateSkillBytesTests
    {
        [global::Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
        public void TheSameBytesAsBefore0_0()
        {
            byte[] Expected()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                CreatureSkill creatureSkill = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSkill(0x80005001u);
                return global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Message(GameMessageOpcode.PrivateUpdateSkill, Writer =>
                {
                    Writer.Write(worldObject.Sequences.GetNextSequence(Sequence.SequenceType.UpdateSkill, creatureSkill.Skill));
                    ushort adjustPP = 1;            // If this is not 0, it appears to trigger the initLevel to be treated as extra XP applied to the skill
                    Writer.Write((uint)creatureSkill.Skill);
                    Writer.Write(creatureSkill.Ranks);
                    Writer.Write(adjustPP);
                    Writer.Write((uint)creatureSkill.AdvancementClass);
                    Writer.Write(creatureSkill.ExperienceSpent);
                    Writer.Write(creatureSkill.InitLevel);            // starting point for advancement of the skill (eg. bonus points)
                    Writer.Write(creatureSkill.PropertiesSkill.ResistanceAtLastCheck);
                    Writer.Write(creatureSkill.PropertiesSkill.LastUsedTime);
                });
            }

            global::ACE.Server.Network.GameMessages.GameMessage Actual()
            {
                WorldObject worldObject = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewObject<global::ACE.Server.WorldObjects.GenericObject>(0x80002000u);
                CreatureSkill creatureSkill = global::ACE.Server.Tests.Network.Outbound.OutboundBytes.NewSkill(0x80005001u);
                return new GameMessagePrivateUpdateSkill(worldObject, creatureSkill);
            }

            global::ACE.Server.Tests.Network.Outbound.OutboundBytes.Same(Expected(), Actual());
        }
    }
}
