using ACE.Entity.Enum;

using RaiseSkillMessage = ACE.Networking.Common.Messages.GameActions.GameActionRaiseSkill;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionRaiseSkill
    {
        [GameAction(GameActionType.RaiseSkill)]
        public static void Handle(Session session, in RaiseSkillMessage message)
        {
            var skill = message.Skill;
            var xpSpent = message.Experience;

            session.Player.HandleActionRaiseSkill(skill, xpSpent);
        }
    }
}
