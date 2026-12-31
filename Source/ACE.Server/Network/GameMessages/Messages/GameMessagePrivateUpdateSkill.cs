using ACE.Server.WorldObjects;
using ACE.Server.WorldObjects.Entity;

using Definition = ACE.Networking.Common.Messages.GameMessages.GameMessagePrivateUpdateSkill;

namespace ACE.Server.Network.GameMessages.Messages
{
    public class GameMessagePrivateUpdateSkill : GameMessage
    {
        public GameMessagePrivateUpdateSkill(WorldObject worldObject, CreatureSkill creatureSkill)
            : base(GameMessageOpcode.PrivateUpdateSkill, GameMessageGroup.UIQueue, BuildMessage(new Definition(
                worldObject.Sequences.GetNextSequence(Sequence.SequenceType.UpdateSkill, creatureSkill.Skill)[0],
                creatureSkill.Skill,
                creatureSkill.Ranks,
                1,
                creatureSkill.AdvancementClass,
                creatureSkill.ExperienceSpent,
                creatureSkill.InitLevel,
                creatureSkill.PropertiesSkill.ResistanceAtLastCheck,
                creatureSkill.PropertiesSkill.LastUsedTime)))
        {
            // the 1 (adjustPP): If this is not 0, it appears to trigger the initLevel to be treated as extra XP applied to the skill
            // creatureSkill.InitLevel: starting point for advancement of the skill (eg. bonus points)
        }
    }
}
