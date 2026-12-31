using ACE.Entity.Enum;

using TrainSkillMessage = ACE.Networking.Common.Messages.GameActions.GameActionTrainSkill;

namespace ACE.Server.Network.GameAction.Actions
{
    public static class GameActionTrainSkill
    {
        [GameAction(GameActionType.TrainSkill)]
        public static void Handle(Session session, in TrainSkillMessage message)
        {
            var skill = message.Skill;
            var creditsSpent = message.Credits;

            session.Player.HandleActionTrainSkill(skill, creditsSpent);
        }
    }
}
